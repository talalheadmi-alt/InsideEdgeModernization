import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, debounceTime, filter, finalize, of, switchMap } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { TextareaDirective } from '../../../../shared/components/ui/textarea/textarea.directive';
import { formatMoney, quantityProblem, removeAngleBrackets } from '../rules/product-form.rules';
import { ProductsApiService } from '../services/products-api.service';
import {
  PRODUCT_LIMITS,
  ProductComponentDto,
  ProductComponentsDto,
  ProductComponentsSaveRequest,
  ProductDto,
  ProductPartCandidate,
  SubFormPermission,
} from '../models/products.models';

export interface ProductComponentsDialogData {
  productKey: number;
  /** The legacy sub-form permission "BundledProduct". */
  permission: SubFormPermission;
  /** The comments of the product form (the legacy popup shows the form's current text). */
  comments?: string | null;
}

/** The latest product after a save (its comments and rowVersion may have changed). */
export type ProductComponentsDialogResult = { product: ProductDto } | undefined;

/** A line of the component grid. */
export interface ComponentLine {
  id: number;
  productId: string;
  manufId: number;
  productDesc: string;
  manufShortName: string;
  mfgListPrice: number;
  qty: string;
  stored: ProductComponentDto | null;
}

export const DISCARD_COMPONENTS_MESSAGE = 'You have unsaved changes to the component parts. Discard them?';
/** Legacy message 20511 (shown when the popup opens). */
export const ASSEMBLY_TRANSFERS_MESSAGE =
  'This bundled product has been assembled or dismantled in inventory transfers. Check the inventory before you change its component parts.';
const CONFLICT_MESSAGE = 'The component parts were changed by another user after you opened them. Reload them, then save again.';

let nextLineId = 1;

function lineOf(part: ProductComponentDto): ComponentLine {
  return {
    id: nextLineId++,
    productId: part.productId,
    manufId: part.manufId,
    productDesc: part.productDesc ?? '',
    manufShortName: part.manufShortName ?? part.manufName ?? '',
    mfgListPrice: part.mfgListPrice,
    qty: String(part.qty),
    stored: part,
  };
}

function sameProduct(a: { productId: string; manufId: number }, b: { productId: string; manufId: number }): boolean {
  return a.productId.trim().toUpperCase() === b.productId.trim().toUpperCase() && a.manufId === b.manufId;
}

/**
 * Components popup (legacy Product\BundledProduct.cs, "Bundled Product ID Profile"): the component parts of a bundled
 * product and the product's comments. Parts are active products found by the first letters of their Product ID; every
 * line needs a quantity greater than 0 (six digits at most); a product cannot be its own part or be listed twice.
 * Save writes the comments (when changed), the removed, the changed and the new lines at once.
 */
@Component({
  selector: 'app-product-components-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, InputDirective, SpinnerComponent, TextareaDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './product-components-dialog.component.html',
})
export class ProductComponentsDialogComponent implements OnInit {
  private readonly api = inject(ProductsApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly dialogRef = inject<DialogRef<ProductComponentsDialogResult>>(DialogRef);
  private readonly search$ = new Subject<string>();
  readonly data = inject<ProductComponentsDialogData>(DIALOG_DATA);

  readonly canUpdate = this.data.permission === 'Update';
  readonly assemblyMessage = ASSEMBLY_TRANSFERS_MESSAGE;
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly commentsMax = PRODUCT_LIMITS.comments;
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly errors = signal<string[]>([]);
  readonly conflict = signal(false);
  readonly product = signal<ProductDto | null>(null);
  readonly hasAssemblyTransfers = signal(false);
  readonly lines = signal<ComponentLine[]>([]);
  readonly removed = signal<ProductComponentDto[]>([]);
  readonly comments = signal('');
  readonly searchText = signal('');
  readonly searching = signal(false);
  readonly candidates = signal<ProductPartCandidate[]>([]);
  private initialComments = '';
  private savedProduct: ProductDto | null = null;

  readonly title = computed(() => `Bundled Product ID Profile${this.product() ? ` - ${this.product()!.productId}` : ''}`);
  readonly listPrice = computed(() => formatMoney(this.product()?.mfgListPrice));
  readonly dirty = computed(
    () =>
      this.removed().length > 0 ||
      this.comments() !== this.initialComments ||
      this.lines().some((line) => !line.stored || line.qty.trim() !== String(line.stored.qty)),
  );

  ngOnInit(): void {
    this.search$
      .pipe(
        debounceTime(300),
        switchMap((text) => {
          if (text.length < PRODUCT_LIMITS.partSearchMin) return of<ProductPartCandidate[] | null>(null);
          this.searching.set(true);
          return this.api.componentParts(text).pipe(finalize(() => this.searching.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (candidates) => this.candidates.set(candidates ?? []),
        error: () => this.candidates.set([]),
      });
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.errors.set([]);
    this.conflict.set(false);
    this.api
      .components(this.data.productKey)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => this.initialize(result, this.data.comments),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The component parts could not be loaded.')),
      });
  }

  money(value: number): string {
    return formatMoney(value);
  }

  onComments(event: Event): void {
    const input = event.target as HTMLTextAreaElement;
    const value = removeAngleBrackets(input.value);
    if (value !== input.value) input.value = value;
    this.comments.set(value);
  }

  /** Legacy quantity cell: digits only, six at most. */
  onQuantity(line: ComponentLine, event: Event): void {
    const input = event.target as HTMLInputElement;
    const value = input.value.replace(/\D/g, '').slice(0, 6);
    if (value !== input.value) input.value = value;
    this.lines.update((lines) => lines.map((l) => (l.id === line.id ? { ...l, qty: value } : l)));
  }

  onSearch(event: Event): void {
    const value = (event.target as HTMLInputElement).value.toUpperCase();
    (event.target as HTMLInputElement).value = value;
    this.searchText.set(value);
    this.search$.next(value.trim());
  }

  /** The legacy grid refuses the bundle itself (20515) and a product already in the grid (11). */
  canAdd(candidate: ProductPartCandidate): boolean {
    const product = this.product();
    return !!product && !sameProduct(candidate, product) && !this.lines().some((line) => sameProduct(line, candidate));
  }

  add(candidate: ProductPartCandidate): void {
    if (!this.canUpdate || !this.canAdd(candidate)) return;
    this.lines.update((lines) => [
      ...lines,
      {
        id: nextLineId++,
        productId: candidate.productId,
        manufId: candidate.manufId,
        productDesc: candidate.productDesc ?? '',
        manufShortName: candidate.manufShortName ?? candidate.manufName ?? '',
        mfgListPrice: candidate.mfgListPrice,
        qty: '',
        stored: null,
      },
    ]);
  }

  remove(line: ComponentLine): void {
    if (!this.canUpdate) return;
    this.lines.update((lines) => lines.filter((l) => l.id !== line.id));
    if (line.stored) this.removed.update((removed) => [...removed, line.stored!]);
  }

  /** The legacy btnSav_Click checks of the lines, as messages with their line numbers. */
  lineErrors(): string[] {
    return this.lines().flatMap((line, index) => {
      const problem = quantityProblem(line.qty);
      const number = index + 1;
      if (problem === 'required') return [`Component part ${number}: enter the quantity.`];
      if (problem === 'positive') return [`Component part ${number}: the quantity must be greater than 0.`];
      if (problem === 'large') return [`Component part ${number}: the quantity can have at most 6 digits.`];
      return [];
    });
  }

  buildRequest(): ProductComponentsSaveRequest {
    const product = this.product()!;
    const request: ProductComponentsSaveRequest = {
      rowVersion: product.rowVersion,
      parts: this.lines().map((line) => ({
        productId: line.productId,
        manufId: line.manufId,
        qty: line.qty.trim() ? Number(line.qty) : null,
        ...(line.stored ? { originalProductId: line.stored.productId, originalManufId: line.stored.manufId, rowVersion: line.stored.rowVersion } : {}),
      })),
      removed: this.removed().map((part) => ({ productId: part.productId, manufId: part.manufId, rowVersion: part.rowVersion })),
    };
    if (this.comments() !== this.initialComments) request.comments = this.comments().trim() || null;
    return request;
  }

  save(): void {
    if (!this.canUpdate || this.saving() || this.loading() || !this.product()) return;
    const errors = this.lineErrors();
    this.errors.set(errors);
    this.error.set(null);
    if (errors.length) return;
    this.saving.set(true);
    this.conflict.set(false);
    this.api
      .saveComponents(this.data.productKey, this.buildRequest())
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.savedProduct = result.product;
          this.initialize(result, undefined);
          this.toasts.success('Component parts saved.');
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  requestClose(): void {
    if (!this.canUpdate || !this.dirty()) {
      this.close();
      return;
    }
    this.confirmations
      .confirm({ title: 'Discard changes?', message: DISCARD_COMPONENTS_MESSAGE, confirmLabel: 'Discard', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.close());
  }

  private close(): void {
    this.dialogRef.close(this.savedProduct ? { product: this.savedProduct } : undefined);
  }

  private initialize(result: ProductComponentsDto, comments: string | null | undefined): void {
    this.product.set(result.product);
    this.hasAssemblyTransfers.set(result.hasAssemblyTransfers);
    this.lines.set(result.parts.map(lineOf));
    this.removed.set([]);
    this.initialComments = (comments === undefined ? result.product.comments : comments) ?? '';
    this.comments.set(this.initialComments);
    this.errors.set([]);
  }

  private handleSaveError(error: unknown): void {
    const problem = toApiProblem(error);
    if (problem.code === ProblemCodes.concurrencyConflict) {
      this.conflict.set(true);
      return;
    }
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      this.errors.set(Object.values(problem.errors).flat());
      return;
    }
    this.error.set(problemMessage(problem, 'The component parts could not be saved. Try again.'));
  }
}
