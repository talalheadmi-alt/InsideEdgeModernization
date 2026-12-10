import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, OnInit, ViewChild, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { filter, finalize, switchMap } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { TextareaDirective } from '../../../../shared/components/ui/textarea/textarea.directive';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { SitesApiService } from '../services/sites-api.service';
import { SITE_COMMENT_MAX_LENGTH, SiteCommentDto, SubFormPermission } from '../models/sites.models';

export interface SiteCommentsDialogData {
  siteId: number;
  siteName: string;
  /** Update with the Sites menu at Update on an unlocked site; View otherwise (legacy GetFormMode). */
  permission: SubFormPermission;
}

/** Legacy message 1108 with "Site Comment ". */
export const COMMENT_SAVED_MESSAGE = 'Site Comment saved.';
export const DELETE_COMMENT_MESSAGE = 'Are you sure you want to delete the comment of this site?';
const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
const CONFLICT_MESSAGE = 'The comment of this site was changed by another user after you opened it. Reload it to see the changes, then save again.';

/** Legacy RemoveSpecialChar(CommentFields): the comment box drops the characters < and >. */
export function removeCommentCharacters(value: string): string {
  return value.replace(/[<>]/g, '');
}

function requiredText(control: AbstractControl): ValidationErrors | null {
  return String(control.value ?? '').trim() ? null : { required: true };
}

/**
 * Site Comments popup (legacy Site\Site_Comments.cs): Site ID, the comment of the site (up to 3000 characters), Last
 * Updated By and Last Updated Date. A site without a comment starts with a read-only box and New; Save is enabled by a
 * change and keeps the popup open with the saved values; Delete removes the comment after a confirmation. An empty
 * comment is refused (legacy message 1007). The popup is read-only with View or for a locked site (legacy GetFormMode
 * is V). The legacy Print button (a print of the form) has no counterpart.
 */
@Component({
  selector: 'app-site-comments-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, FormFieldComponent, ReactiveFormsModule, SpinnerComponent, TextareaDirective],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './site-comments-dialog.component.html',
})
export class SiteCommentsDialogComponent implements OnInit {
  private readonly api = inject(SitesApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  readonly data = inject<SiteCommentsDialogData>(DIALOG_DATA);

  @ViewChild('commentBox') private commentBox?: ElementRef<HTMLTextAreaElement>;

  readonly title = `Site Comments of ${this.data.siteId} - ${this.data.siteName}`;
  readonly canUpdate = this.data.permission === 'Update';
  readonly maxLength = SITE_COMMENT_MAX_LENGTH;
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly record = signal<SiteCommentDto | null>(null);
  /** Legacy btnNew_Click: the box of a site without a comment opens for typing. */
  readonly adding = signal(false);

  readonly form = new FormGroup({
    comments: new FormControl('', { nonNullable: true, validators: [requiredText, Validators.maxLength(SITE_COMMENT_MAX_LENGTH)] }),
  });

  readonly hasComment = computed(() => !!this.record()?.rowVersion);
  /** The comment can be typed and saved: Update, and a stored comment or New pressed. */
  readonly editable = computed(() => this.canUpdate && (this.hasComment() || this.adding()));
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDt));

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.conflict.set(false);
    this.api
      .comment(this.data.siteId)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (record) => this.show(record),
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This site no longer exists.');
            this.dialogRef.close();
          } else {
            this.error.set(problemMessage(problem, 'The site comment could not be loaded.'));
          }
        },
      });
  }

  commentError(): string | null {
    const control = this.form.controls.comments;
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    if (control.errors?.['required']) return 'Comments is required.';
    if (control.errors?.['maxlength']) return `Comments can have at most ${SITE_COMMENT_MAX_LENGTH} characters.`;
    return null;
  }

  /** Legacy txtComment_TextChanged: the characters < and > are removed as they are typed or pasted. */
  onInput(event: Event): void {
    const box = event.target as HTMLTextAreaElement;
    const cleaned = removeCommentCharacters(box.value);
    if (cleaned === box.value) return;
    const caret = Math.max(0, (box.selectionStart ?? cleaned.length) - (box.value.length - cleaned.length));
    box.value = cleaned;
    box.setSelectionRange(caret, caret);
    this.form.controls.comments.setValue(cleaned);
  }

  /** Legacy New: only a site without a comment. */
  startNew(): void {
    if (!this.canUpdate || this.hasComment()) return;
    this.adding.set(true);
    this.commentBox?.nativeElement.focus();
  }

  save(): void {
    if (!this.editable() || this.saving() || this.loading()) return;
    const control = this.form.controls.comments;
    control.markAsTouched();
    if (control.invalid) return;
    this.saving.set(true);
    this.error.set(null);
    this.conflict.set(false);
    this.api
      .saveComment(this.data.siteId, { comments: control.value.trim(), rowVersion: this.record()?.rowVersion ?? null })
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success(COMMENT_SAVED_MESSAGE);
          this.show(saved);
        },
        error: (error: unknown) => this.handleError(error, 'The site comment could not be saved.'),
      });
  }

  /** Legacy Delete then Save: the comment is removed after a confirmation. */
  remove(): void {
    if (!this.canUpdate || !this.hasComment() || this.saving()) return;
    this.confirmations
      .confirm({ title: 'Delete comment?', message: DELETE_COMMENT_MESSAGE, confirmLabel: 'Delete', tone: 'danger' })
      .pipe(
        filter(Boolean),
        switchMap(() => {
          this.saving.set(true);
          this.error.set(null);
          this.conflict.set(false);
          return this.api.deleteComment(this.data.siteId).pipe(finalize(() => this.saving.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success('Site Comment deleted.');
          this.load();
        },
        error: (error: unknown) => {
          if (toApiProblem(error).status === 404) this.load();
          else this.handleError(error, 'The site comment could not be deleted.');
        },
      });
  }

  /** Legacy Site_Comments_FormClosing: unsaved text is kept only if the user does not discard it. */
  requestClose(): void {
    if (!this.editable() || !this.form.dirty) {
      this.dialogRef.close();
      return;
    }
    this.confirmations
      .confirm({ title: 'Discard changes?', message: DISCARD_CHANGES_MESSAGE, confirmLabel: 'Discard', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.dialogRef.close());
  }

  private show(record: SiteCommentDto): void {
    this.record.set(record);
    this.adding.set(false);
    this.form.reset({ comments: record.comments ?? '' });
  }

  private handleError(error: unknown, fallback: string): void {
    const problem = toApiProblem(error);
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      const unmatched = applyProblemToForm(this.form, problem);
      if (unmatched.length) this.error.set(unmatched.join(' '));
      return;
    }
    if (problem.code === ProblemCodes.concurrencyConflict) {
      this.conflict.set(true);
      return;
    }
    if (problem.status === 404) {
      this.toasts.warning('This site no longer exists.');
      this.dialogRef.close();
      return;
    }
    this.error.set(problemMessage(problem, fallback));
  }
}
