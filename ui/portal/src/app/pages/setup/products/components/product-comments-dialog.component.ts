import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, filter, finalize, forkJoin, of, switchMap } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { TextareaDirective } from '../../../../shared/components/ui/textarea/textarea.directive';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { formatLegacyDate, removeAngleBrackets } from '../rules/product-form.rules';
import { ProductsApiService } from '../services/products-api.service';
import { PRODUCT_LIMITS, ProductCodeOption, ProductCommentDto, SubFormPermission } from '../models/products.models';

export interface ProductCommentsDialogData {
  productKey: number;
  productId: string;
  productDesc: string;
  /** The legacy sub-form permission "InternalComments". */
  permission: SubFormPermission;
}

/** Legacy message 2032. */
export const MEMO_CODE_REQUIRED = 'Select a memo code.';
/** Legacy message 17. */
export const COMMENT_REQUIRED = 'Enter a comment.';

/**
 * Internal Comments popup (legacy Product\ProductComments.cs): the PROD-PCK and PROD-STA comments of the product. A new
 * comment needs a memo code and a text (500 characters at most); the comment date is the server time. Add and delete
 * save at once; delete asks first (legacy 914).
 */
@Component({
  selector: 'app-product-comments-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, SelectFieldComponent, SpinnerComponent, TextareaDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './product-comments-dialog.component.html',
})
export class ProductCommentsDialogComponent implements OnInit {
  private readonly api = inject(ProductsApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  readonly data = inject<ProductCommentsDialogData>(DIALOG_DATA);

  readonly title = `Product Internal Comments of ${this.data.productId}`;
  readonly canUpdate = this.data.permission === 'Update';
  readonly maxLength = PRODUCT_LIMITS.internalComment;
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly rows = signal<ProductCommentDto[]>([]);
  readonly memoCodes = signal<ProductCodeOption[]>([]);
  readonly memoCode = signal('');
  readonly comment = signal('');
  readonly memoOptions = computed(() => this.memoCodes().map((code) => ({ value: code.code, label: `${code.code} - ${code.description}` })));

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    forkJoin({
      rows: this.api.comments(this.data.productKey),
      codes: this.canUpdate ? this.api.memoCodes().pipe(catchError(() => of<ProductCodeOption[]>([]))) : of<ProductCodeOption[]>([]),
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ rows, codes }) => {
          this.rows.set(rows);
          this.memoCodes.set(codes);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The comments could not be loaded.')),
      });
  }

  commentDate(row: ProductCommentDto): string {
    return formatLegacyDate(row.commentDt);
  }

  updated(row: ProductCommentDto): string {
    return formatLegacyDateTime(row.lastUpdateDt);
  }

  setMemoCode(value: string): void {
    this.memoCode.set(value);
  }

  /** Legacy comment cell: no < or > while typing. */
  onComment(event: Event): void {
    const input = event.target as HTMLTextAreaElement;
    const value = removeAngleBrackets(input.value);
    if (value !== input.value) input.value = value;
    this.comment.set(value);
  }

  add(): void {
    if (!this.canUpdate || this.busy()) return;
    const memoCode = this.memoCode().trim();
    const comments = this.comment().trim();
    if (!memoCode) {
      this.error.set(MEMO_CODE_REQUIRED);
      return;
    }
    if (!comments) {
      this.error.set(COMMENT_REQUIRED);
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    this.api
      .addComment(this.data.productKey, { commentTypeCd: memoCode, comments })
      .pipe(
        finalize(() => this.busy.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (rows) => {
          this.rows.set(rows);
          this.memoCode.set('');
          this.comment.set('');
          this.toasts.success('Comment saved.');
        },
        error: (error: unknown) => this.error.set(this.messageOf(error, 'The comment could not be saved.')),
      });
  }

  remove(row: ProductCommentDto): void {
    if (!this.canUpdate || this.busy()) return;
    this.confirmations
      .confirm({ title: 'Delete comment?', message: 'Do you want to delete this comment?', confirmLabel: 'Delete', tone: 'danger' })
      .pipe(
        filter(Boolean),
        switchMap(() => {
          this.busy.set(true);
          this.error.set(null);
          return this.api.deleteComment(this.data.productKey, row.commentKey, row.rowVersion).pipe(finalize(() => this.busy.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success('Comment deleted.');
          this.load();
        },
        error: (error: unknown) => {
          const message = this.messageOf(error, 'The comment could not be deleted.');
          this.load();
          this.error.set(message);
        },
      });
  }

  private messageOf(error: unknown, fallback: string): string {
    const problem = toApiProblem(error);
    if (problem.code === ProblemCodes.concurrencyConflict) return 'The comment was changed by another user. The list was reloaded.';
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      const messages = Object.values(problem.errors).flat();
      if (messages.length) return messages.join(' ');
    }
    return problemMessage(problem, fallback);
  }
}
