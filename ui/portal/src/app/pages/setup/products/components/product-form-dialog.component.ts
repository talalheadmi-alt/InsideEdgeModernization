import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Observable, catchError, filter, finalize, forkJoin, of, switchMap } from 'rxjs';
import { AuthService } from '../../../../core/auth/auth.service';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { FlagSwitchComponent } from '../../../../shared/components/form/flag-switch/flag-switch.component';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { LookupOption, LookupSelectComponent, LookupSource } from '../../../../shared/components/form/lookup-select/lookup-select.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { TextareaDirective } from '../../../../shared/components/ui/textarea/textarea.directive';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { NONE, formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { ProductCommentsDialogComponent, ProductCommentsDialogData } from './product-comments-dialog.component';
import { ProductComponentsDialogComponent, ProductComponentsDialogData, ProductComponentsDialogResult } from './product-components-dialog.component';
import {
  cleanDescription,
  cleanProductId,
  defaultMaintenanceTaxCode,
  formatMoney,
  listPriceProblem,
  parseListPrice,
  removeAngleBrackets,
  taxCodeLabel,
} from '../rules/product-form.rules';
import { ProductHistoryDialogComponent, ProductHistoryDialogData } from './product-history-dialog.component';
import { ProductsApiService } from '../services/products-api.service';
import {
  Flag,
  PRODUCT_LIMITS,
  ProductCodeOption,
  ProductDto,
  ProductManufacturerOption,
  ProductOptions,
  ProductSaveFields,
  ProductTaxCodeOption,
} from '../models/products.models';

export type ProductDialogMode = 'create' | 'edit' | 'view';

export interface ProductFormDialogData {
  mode: ProductDialogMode;
  productKey?: number;
}

/** saved: a product was saved (the dialog stays open after a save); deleted; missing: it no longer exists. */
export type ProductFormDialogResult = { kind: 'saved' } | { kind: 'deleted' } | { kind: 'missing' };

export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
const CONFLICT_MESSAGE = 'This product was changed by another user after you opened it. Reload it to see the changes, then save again.';
const NO_OPTIONS: ProductOptions = { componentsPermission: 'None', commentsPermission: 'None', serialIndicatorPermission: 'None' };
const MANUFACTURER_MATCHES = 50;

type TextControl = 'productId' | 'productDesc' | 'comments';
type SelectControl = 'prodClassCd' | 'stockingCd' | 'taxCdType' | 'maintTaxCdType' | 'prodInvTypeCd';
type Option = { value: string; label: string };

/** A trimmed value of at least this many characters (blank is left to Validators.required). */
function minTrimmed(length: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = String(control.value ?? '').trim();
    return value && value.length < length ? { tooShort: true } : null;
  };
}

function listPriceValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const problem = listPriceProblem(String(control.value ?? ''));
    return problem ? { [problem]: true } : null;
  };
}

/** "yyyy-MM-ddTHH:mm:ss" of a local time (the form of the API dates). */
function localIso(date: Date): string {
  const pad = (n: number): string => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}:${pad(date.getSeconds())}`;
}

function trimmedOrNull(value: string | null | undefined): string | null {
  const text = (value ?? '').trim();
  return text ? text : null;
}

function flag(value: string): Flag {
  return value === 'Y' ? 'Y' : 'N';
}

/**
 * Add or edit one product (read-only without the Update permission). Fields, captions and rules of legacy
 * ProductMaintainance.cs: a new product needs a Product ID and Product Desc of two characters at least (upper case),
 * a manufacturer, the list price (not negative, 7 digits and 2 decimals), stocking code, tax code and inventory
 * tracking; it starts Active, Serial Ind and ARS Consumable Ind checked and with the SM020200 maintenance tax code. A
 * changed product also needs the maintenance tax code. Serial Ind follows the field permission "chkSerialInd";
 * Bundled Product stays checked while the product has component parts. The dialog stays open after a save (legacy
 * screen) and opens Components, Internal Comments and Product History of a saved product; Delete Product keeps the
 * legacy checks.
 */
@Component({
  selector: 'app-product-form-dialog',
  imports: [
    AlertComponent,
    ButtonComponent,
    DialogShellComponent,
    FlagSwitchComponent,
    FormFieldComponent,
    InputDirective,
    LookupSelectComponent,
    ReactiveFormsModule,
    SelectFieldComponent,
    SpinnerComponent,
    TextareaDirective,
  ],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './product-form-dialog.component.html',
})
export class ProductFormDialogComponent implements OnInit {
  private readonly api = inject(ProductsApiService);
  private readonly auth = inject(AuthService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogs = inject(DialogService);
  private readonly dialogRef = inject<DialogRef<ProductFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<ProductFormDialogData>(DIALOG_DATA);
  readonly mode = signal<ProductDialogMode>(this.data.mode);
  readonly readOnly = computed(() => this.mode() === 'view');
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly limits = PRODUCT_LIMITS;
  private readonly openedAt = localIso(new Date());
  private changed = false;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly record = signal<ProductDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly manufacturers = signal<ProductManufacturerOption[]>([]);
  readonly classes = signal<ProductCodeOption[]>([]);
  readonly stockingCodes = signal<ProductCodeOption[]>([]);
  readonly inventoryTypes = signal<ProductCodeOption[]>([]);
  readonly taxCodes = signal<ProductTaxCodeOption[]>([]);
  readonly options = signal<ProductOptions>(NO_OPTIONS);

  readonly form = new FormGroup({
    productId: new FormControl('', { nonNullable: true }),
    manufId: new FormControl<number | null>(null),
    productDesc: new FormControl('', { nonNullable: true }),
    prodClassCd: new FormControl(NONE, { nonNullable: true }),
    mfgListPrice: new FormControl('', { nonNullable: true, validators: [listPriceValidator()] }),
    stockingCd: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    taxCdType: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    maintTaxCdType: new FormControl('', { nonNullable: true }),
    prodInvTypeCd: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    comments: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(PRODUCT_LIMITS.comments)] }),
    activeInd: new FormControl<string>('Y', { nonNullable: true }),
    serialInd: new FormControl<string>('Y', { nonNullable: true }),
    countableInd: new FormControl<string>('N', { nonNullable: true }),
    bundledProdInd: new FormControl<string>('N', { nonNullable: true }),
    prod360ConsumableInd: new FormControl<string>('Y', { nonNullable: true }),
  });

  readonly manufacturerSource: LookupSource = {
    search: (term) => of(this.manufacturerMatches(term)),
    resolve: (value) => of(this.manufacturerOptions().find((option) => String(option.value) === String(value)) ?? null),
  };

  readonly title = computed(() => {
    const record = this.record();
    if (this.mode() === 'create') return 'New Product';
    return `${this.mode() === 'edit' ? 'Edit' : 'View'} Product${record ? ` ${record.productId}` : ''}`;
  });
  readonly canChangeSerial = computed(() => this.options().serialIndicatorPermission === 'Update');
  readonly bundledLocked = computed(() => !!this.record()?.hasComponents && this.record()!.bundledProdInd === 'Y');
  readonly lastCost = computed(() => formatMoney(this.record()?.lastCost ?? 0));
  readonly enteredBy = computed(() => {
    const record = this.record();
    if (record) return record.enteredByName ?? String(record.enteredBy);
    const user = this.auth.user();
    return user ? `${user.employeeId} - ${user.fullName}` : '';
  });
  readonly enteredDate = computed(() => formatLegacyDateTime(this.record()?.enteredDt ?? this.openedAt));
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDt));
  readonly manufacturerOptions = computed<LookupOption[]>(() =>
    this.manufacturers().map((m) => ({ value: m.manufId, label: `${m.manufName}${m.manufShortName ? ` (${m.manufShortName})` : ''}` })),
  );
  readonly classOptions = computed<Option[]>(() => [
    { value: NONE, label: 'NONE' },
    ...this.withCurrent(
      this.classes().map((c) => ({ value: c.code, label: `${c.code} - ${c.description}` })),
      this.record()?.prodClassCd,
      this.record()?.prodClassDesc,
    ),
  ]);
  readonly stockingOptions = computed<Option[]>(() =>
    this.withCurrent(
      this.stockingCodes().map((c) => ({ value: c.code, label: `${c.code} - ${c.description}` })),
      this.record()?.stockingCd,
      this.record()?.stockingDesc,
    ),
  );
  readonly inventoryOptions = computed<Option[]>(() =>
    this.withCurrent(
      this.inventoryTypes().map((c) => ({ value: c.code, label: `${c.code} - ${c.description}` })),
      this.record()?.prodInvTypeCd,
      this.record()?.prodInvTypeDesc,
    ),
  );
  readonly taxOptions = computed<Option[]>(() => this.withCurrent(this.taxCodes().map((t) => ({ value: t.taxCdType, label: taxCodeLabel(t) })), this.record()?.taxCdType, null));
  readonly maintTaxOptions = computed<Option[]>(() =>
    this.withCurrent(this.taxCodes().map((t) => ({ value: t.taxCdType, label: taxCodeLabel(t) })), this.record()?.maintTaxCdType, null),
  );
  /** Legacy buttons of a saved product. */
  readonly canDelete = computed(() => this.mode() === 'edit' && !!this.record());
  readonly canOpenComponents = computed(() => !!this.record() && this.record()!.bundledProdInd === 'Y' && this.options().componentsPermission !== 'None');
  readonly canOpenComments = computed(() => !!this.record() && this.options().commentsPermission !== 'None');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const key = this.record()?.productKey ?? this.data.productKey;
    const record$: Observable<ProductDto | null> = key !== undefined && this.mode() !== 'create' ? this.api.get(key) : of(null);
    forkJoin({
      manufacturers: this.mode() === 'create' ? this.api.manufacturers() : of<ProductManufacturerOption[]>([]),
      classes: this.api.productClasses(),
      stocking: this.api.stockingCodes(),
      inventory: this.api.inventoryTypes(),
      taxes: this.api.taxCodes(),
      options: this.readOnly() ? of(NO_OPTIONS) : this.api.options().pipe(catchError(() => of(NO_OPTIONS))),
      record: record$,
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ manufacturers, classes, stocking, inventory, taxes, options, record }) => {
          this.manufacturers.set(manufacturers);
          this.classes.set(classes);
          this.stockingCodes.set(stocking);
          this.inventoryTypes.set(inventory);
          this.taxCodes.set(taxes);
          this.options.set(options);
          this.initialize(record);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This product no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The product could not be loaded. Try again.'));
          }
        },
      });
  }

  private initialize(record: ProductDto | null): void {
    this.record.set(record);
    const creating = !record;
    const controls = this.form.controls;
    this.form.enable({ emitEvent: false });
    this.form.reset(
      record
        ? {
            productId: record.productId,
            manufId: record.manufId,
            productDesc: record.productDesc ?? '',
            prodClassCd: record.prodClassCd?.trim() || NONE,
            mfgListPrice: record.mfgListPrice.toFixed(2),
            stockingCd: record.stockingCd?.trim() ?? '',
            taxCdType: record.taxCdType?.trim() ?? '',
            maintTaxCdType: record.maintTaxCdType?.trim() ?? '',
            prodInvTypeCd: record.prodInvTypeCd?.trim() ?? '',
            comments: record.comments ?? '',
            activeInd: record.activeInd,
            serialInd: record.serialInd,
            countableInd: record.countableInd,
            bundledProdInd: record.bundledProdInd,
            prod360ConsumableInd: record.prod360ConsumableInd,
          }
        : {
            // Legacy NewProduct: Active, Serial Ind and ARS Consumable Ind checked; the SM020200 maintenance tax code.
            productId: '',
            manufId: null,
            productDesc: '',
            prodClassCd: NONE,
            mfgListPrice: '',
            stockingCd: '',
            taxCdType: '',
            maintTaxCdType: defaultMaintenanceTaxCode(this.taxCodes()),
            prodInvTypeCd: '',
            comments: '',
            activeInd: 'Y',
            serialInd: 'Y',
            countableInd: 'N',
            bundledProdInd: 'N',
            prod360ConsumableInd: 'Y',
          },
      { emitEvent: false },
    );
    controls.productId.setValidators(creating ? [Validators.required, Validators.maxLength(PRODUCT_LIMITS.productId), minTrimmed(PRODUCT_LIMITS.newProductMin)] : []);
    controls.manufId.setValidators(creating ? [Validators.required] : []);
    controls.productDesc.setValidators(
      creating
        ? [Validators.required, Validators.maxLength(PRODUCT_LIMITS.productDesc), minTrimmed(PRODUCT_LIMITS.newProductMin)]
        : [Validators.required, Validators.maxLength(PRODUCT_LIMITS.productDesc)],
    );
    controls.maintTaxCdType.setValidators(creating ? [] : [Validators.required]);
    if (!creating) {
      controls.productId.disable({ emitEvent: false });
      controls.manufId.disable({ emitEvent: false });
    }
    this.applyFlagStates();
    if (this.readOnly()) this.form.disable({ emitEvent: false });
    this.form.markAsPristine();
    this.form.markAsUntouched();
    Object.values(controls).forEach((control) => control.updateValueAndValidity({ emitEvent: false }));
  }

  /** Serial Ind needs the field permission; Bundled Product stays checked while there are component parts. */
  private applyFlagStates(): void {
    const { serialInd, bundledProdInd } = this.form.controls;
    if (this.canChangeSerial() && !this.readOnly()) serialInd.enable({ emitEvent: false });
    else serialInd.disable({ emitEvent: false });
    if (this.bundledLocked() || this.readOnly()) bundledProdInd.disable({ emitEvent: false });
    else bundledProdInd.enable({ emitEvent: false });
  }

  errorOf(name: string, label: string): string | null {
    const control = this.form.get(name);
    if (!control) return null;
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return `${label} is required.`;
    if (errors['tooShort']) return `${label} must have at least 2 characters.`;
    if (errors['maxlength']) return `${label} can have at most ${(errors['maxlength'] as { requiredLength: number }).requiredLength} characters.`;
    if (errors['negative']) return 'Manufacturer List Price cannot be negative.';
    if (errors['digits']) return 'Use at most 7 digits before and 2 after the decimal point.';
    if (errors['format']) return 'Enter the price as a number, for example 125.50.';
    return null;
  }

  /** Legacy text boxes: Product ID and Product Desc upper case; the characters the legacy boxes remove are dropped while typing. */
  onText(event: Event, name: TextControl): void {
    const input = event.target as HTMLInputElement | HTMLTextAreaElement;
    const transform = name === 'productId' ? cleanProductId : name === 'productDesc' ? cleanDescription : removeAngleBrackets;
    const start = input.selectionStart ?? input.value.length;
    const value = transform(input.value);
    if (value !== input.value) {
      const caret = Math.max(0, start - (input.value.length - value.length));
      input.value = value;
      input.setSelectionRange(caret, caret);
    }
    this.form.controls[name].setValue(value);
  }

  setSelect(name: SelectControl, value: string): void {
    const control = this.form.controls[name];
    if (control.value === value) return;
    control.setValue(value);
    control.markAsDirty();
    control.markAsTouched();
  }

  requestClose(): void {
    if (this.readOnly() || !this.form.dirty) {
      this.close();
      return;
    }
    this.confirmations
      .confirm({ title: 'Discard changes?', message: DISCARD_CHANGES_MESSAGE, confirmLabel: 'Discard', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.close());
  }

  save(): void {
    if (this.saving() || this.readOnly() || this.loading()) return;
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      this.formError.set('Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    const payload = this.buildPayload();
    const record = this.record();
    const raw = this.form.getRawValue();
    this.saving.set(true);
    this.conflict.set(false);
    const request: Observable<ProductDto> = record
      ? this.api.update(record.productKey, { ...payload, rowVersion: record.rowVersion })
      : this.api.create({ ...payload, productId: cleanProductId(raw.productId).trim(), manufId: Number(raw.manufId) });
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success('Product saved.');
          this.changed = true;
          this.mode.set('edit');
          this.initialize(saved);
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /** The request body: text trimmed and upper case like the legacy boxes, NONE and blanks as null. */
  buildPayload(): ProductSaveFields {
    const v = this.form.getRawValue();
    return {
      productDesc: cleanDescription(v.productDesc).trim(),
      prodClassCd: v.prodClassCd === NONE ? null : trimmedOrNull(v.prodClassCd),
      mfgListPrice: parseListPrice(v.mfgListPrice),
      stockingCd: v.stockingCd.trim(),
      taxCdType: v.taxCdType.trim(),
      maintTaxCdType: trimmedOrNull(v.maintTaxCdType),
      prodInvTypeCd: v.prodInvTypeCd.trim(),
      comments: trimmedOrNull(v.comments),
      activeInd: flag(v.activeInd),
      serialInd: flag(v.serialInd),
      countableInd: flag(v.countableInd),
      bundledProdInd: flag(v.bundledProdInd),
      prod360ConsumableInd: flag(v.prod360ConsumableInd),
    };
  }

  /** Legacy btnDeleteProduct_Click: asks first (legacy 2047); the API refuses a product with component parts or in use (2036). */
  deleteProduct(): void {
    const record = this.record();
    if (!record || !this.canDelete() || this.saving()) return;
    this.confirmations
      .confirm({ title: 'Delete product?', message: `Delete product ${record.productId}?`, confirmLabel: 'Delete', tone: 'danger' })
      .pipe(
        filter(Boolean),
        switchMap(() => {
          this.saving.set(true);
          this.formError.set(null);
          return this.api.delete(record.productKey, record.rowVersion).pipe(finalize(() => this.saving.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success('Product deleted.');
          this.dialogRef.close({ kind: 'deleted' });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  openComponents(): void {
    const record = this.record();
    if (!record || !this.canOpenComponents()) return;
    this.dialogs
      .open<ProductComponentsDialogResult, ProductComponentsDialogData>(ProductComponentsDialogComponent, {
        data: { productKey: record.productKey, permission: this.options().componentsPermission, comments: this.form.controls.comments.value },
        size: 'xl',
        ariaLabel: 'Components',
        disableClose: this.options().componentsPermission === 'Update',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.applyProduct(result.product);
      });
  }

  openComments(): void {
    const record = this.record();
    if (!record || !this.canOpenComments()) return;
    this.dialogs.open<void, ProductCommentsDialogData>(ProductCommentsDialogComponent, {
      data: { productKey: record.productKey, productId: record.productId, productDesc: record.productDesc, permission: this.options().commentsPermission },
      size: 'xl',
      ariaLabel: 'Internal Comments',
    });
  }

  openHistory(): void {
    const record = this.record();
    if (!record) return;
    this.dialogs.open<void, ProductHistoryDialogData>(ProductHistoryDialogComponent, {
      data: { productKey: record.productKey, productId: record.productId, productDesc: record.productDesc },
      size: 'xl',
      ariaLabel: 'Product History',
    });
  }

  /** After a Components save: the new rowVersion, and the comments when the popup saved them. */
  private applyProduct(product: ProductDto): void {
    const previous = this.record();
    this.record.set(product);
    this.changed = true;
    if ((product.comments ?? '') !== (previous?.comments ?? '')) {
      this.form.controls.comments.setValue(product.comments ?? '', { emitEvent: false });
      this.form.controls.comments.markAsPristine();
    }
    this.applyFlagStates();
  }

  private close(): void {
    this.dialogRef.close(this.changed ? { kind: 'saved' } : undefined);
  }

  private handleSaveError(error: unknown): void {
    const problem = toApiProblem(error);
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      const unmatched = applyProblemToForm(this.form, problem);
      this.formError.set(unmatched.length ? unmatched.join(' ') : 'Check the highlighted fields.');
      return;
    }
    if (problem.code === ProblemCodes.concurrencyConflict) {
      this.conflict.set(true);
      return;
    }
    if (problem.status === 404) {
      this.toasts.warning('This product no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'Product save failed. Try again.') + reference);
  }

  private manufacturerMatches(term: string): LookupOption[] {
    const text = term.trim().toUpperCase();
    const options = this.manufacturerOptions();
    const matches = text ? options.filter((o) => String(o.value) === text || o.label.toUpperCase().includes(text)) : options;
    return matches.slice(0, MANUFACTURER_MATCHES);
  }

  /** The options plus the stored code when it is no longer in the list (the legacy shows the stored value). */
  private withCurrent(options: Option[], code: string | null | undefined, description: string | null | undefined): Option[] {
    const current = (code ?? '').trim();
    if (current && !options.some((o) => o.value === current)) {
      return [...options, { value: current, label: description?.trim() ? `${current} - ${description.trim()} (inactive)` : `${current} (inactive)` }];
    }
    return options;
  }
}
