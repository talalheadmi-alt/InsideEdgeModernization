import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Observable, catchError, filter, finalize, forkJoin, of } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { FlagSwitchComponent } from '../../../../shared/components/form/flag-switch/flag-switch.component';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { parseLocalDateTime } from '../../../../shared/utils/format';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { formatToMask, matchesMask, removeMaskLiterals } from '../../../../shared/utils/input-mask';
import { legacyEmailListValidator } from '../../../../shared/utils/legacy-email';
import { NONE, countryOf, defaultCountry, formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { VendorContactsDialogComponent, VendorContactsDialogData } from './vendor-contacts-dialog.component';
import { VendorEmployeesDialogComponent, VendorEmployeesDialogData } from './vendor-employees-dialog.component';
import { VendorsApiService } from '../services/vendors-api.service';
import {
  Flag,
  PRODUCT_ONLY_TYPE,
  VendorCodeOption,
  VendorCountryLookup,
  VendorCreateRequest,
  VendorDto,
  VendorOptions,
  VendorStateLookup,
} from '../models/vendors.models';

export type VendorDialogMode = 'create' | 'edit' | 'view';

export interface VendorFormDialogData {
  mode: VendorDialogMode;
  vndrId?: number;
}

export type VendorFormDialogResult = { kind: 'saved'; record: VendorDto } | { kind: 'missing' };

export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
/** Legacy mask of the Federal Tax ID text box. */
export const FED_TAX_ID_MASK = '##-#######';
export const EMAIL_SEPARATOR = ',';
const CONFLICT_MESSAGE = 'This vendor was changed by another user after you opened it. Reload it to see the changes, then save again.';
const NO_OPTIONS: VendorOptions = { employeePermission: 'None', contactPermission: 'None' };

type ControlName =
  | 'vndrName'
  | 'vndrTypeCd'
  | 'termsCd'
  | 'vndrAddr1'
  | 'vndrAddr2'
  | 'vndrCountry'
  | 'vndrCity'
  | 'vndrZip'
  | 'vndrPhoneNum'
  | 'vndrCustId'
  | 'acctngVndrCd'
  | 'fedTaxId'
  | 'vndrWebAddr'
  | 'vndrEmail'
  | 'vndrOrdEmail';
type UpperControl = 'vndrName' | 'vndrAddr1' | 'vndrAddr2' | 'vndrCity' | 'vndrCustId' | 'acctngVndrCd';
type Option = { value: string; label: string };

function trimmedOrNull(value: string | null | undefined): string | null {
  const text = (value ?? '').trim();
  return text ? text : null;
}

/** "2016-04-20T00:00:00" -> "04/20/2016". */
export function formatLegacyDate(value: string | Date | null | undefined): string {
  const date = value instanceof Date ? value : parseLocalDateTime(value);
  if (!date) return '';
  const pad = (n: number): string => String(n).padStart(2, '0');
  return `${pad(date.getMonth() + 1)}/${pad(date.getDate())}/${date.getFullYear()}`;
}

/**
 * Add or edit one vendor (read-only without the Update permission). Fields, captions and rules of legacy Vendor.cs:
 * Vendor Name, Vendor Type, Terms, Zip and Phone are required; the zip and phone fill the masks of the country; the
 * e-mail lists are comma separated addresses; text boxes are upper case. An existing vendor opens its Vendor Contact
 * and Vendor Employee popups (by sub-form permission; no Vendor Employee for Product Only vendors).
 */
@Component({
  selector: 'app-vendor-form-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, FlagSwitchComponent, FormFieldComponent, InputDirective, ReactiveFormsModule, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './vendor-form-dialog.component.html',
})
export class VendorFormDialogComponent implements OnInit {
  private readonly api = inject(VendorsApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogs = inject(DialogService);
  private readonly dialogRef = inject<DialogRef<VendorFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<VendorFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly fedTaxIdMask = FED_TAX_ID_MASK;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly record = signal<VendorDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly vendorTypes = signal<VendorCodeOption[]>([]);
  readonly terms = signal<VendorCodeOption[]>([]);
  readonly countries = signal<VendorCountryLookup[]>([]);
  readonly states = signal<VendorStateLookup[]>([]);
  readonly options = signal<VendorOptions>(NO_OPTIONS);
  private readonly country = signal<VendorCountryLookup | undefined>(undefined);

  readonly form = new FormGroup({
    vndrId: new FormControl({ value: '', disabled: true }, { nonNullable: true }),
    vndrName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(30)] }),
    vndrTypeCd: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    termsCd: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    vndrAddr1: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    vndrAddr2: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    vndrCountry: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(3)] }),
    vndrState: new FormControl(NONE, { nonNullable: true }),
    vndrCity: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(35)] }),
    vndrZip: new FormControl('', { nonNullable: true, validators: [Validators.required, this.zipValidator()] }),
    vndrPhoneNum: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(20), this.phoneValidator()] }),
    vndrCustId: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(30)] }),
    acctngVndrCd: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(8)] }),
    fedTaxId: new FormControl('', { nonNullable: true, validators: [fedTaxIdValidator()] }),
    vndrWebAddr: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(50)] }),
    vndrEmail: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(200), legacyEmailListValidator(EMAIL_SEPARATOR)] }),
    vndrOrdEmail: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(200), legacyEmailListValidator(EMAIL_SEPARATOR)] }),
    activeInd: new FormControl<string>('Y', { nonNullable: true }),
  });

  readonly title = computed(() => {
    const record = this.record();
    if (this.mode === 'create') return 'New Vendor';
    const name = record ? ` ${record.vndrId} - ${record.vndrName}` : '';
    return `${this.mode === 'edit' ? 'Edit' : 'View'} Vendor${name}`;
  });
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDt));
  readonly enteredDate = computed(() => (this.record() ? formatLegacyDate(this.record()!.enteredDt) : formatLegacyDate(new Date())));
  readonly zipMask = computed(() => this.country()?.zipMask?.trim() || '');
  readonly phoneMask = computed(() => this.country()?.phoneMask?.trim() || '');
  readonly typeOptions = computed<Option[]>(() => this.withCurrent(this.vendorTypes(), this.record()?.vndrTypeCd, this.record()?.vndrTypeDesc));
  readonly termsOptions = computed<Option[]>(() =>
    this.withCurrent(this.terms(), this.record()?.termsCd, this.record()?.termsCdDesc).map((option) => ({
      value: option.value,
      label: option.label === option.value ? option.value : `${option.value} - ${option.label}`,
    })),
  );
  readonly countryOptions = computed<Option[]>(() => this.countries().map((c) => ({ value: c.countryCode, label: `${c.countryCode} - ${c.countryName}` })));
  readonly stateOptions = computed<Option[]>(() => [
    { value: NONE, label: 'NONE' },
    ...this.states().map((s) => ({ value: s.stateCode, label: `${s.stateCode} - ${s.stateName}` })),
  ]);
  /** Legacy btnContact / btnEmployee: only for a saved vendor; Vendor Employee is hidden for Product Only. */
  readonly canOpenContacts = computed(() => !!this.record() && this.options().contactPermission !== 'None');
  readonly canOpenEmployees = computed(
    () => !!this.record() && this.options().employeePermission !== 'None' && (this.record()!.vndrTypeCd ?? '').trim().toUpperCase() !== PRODUCT_ONLY_TYPE,
  );

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const record$: Observable<VendorDto | null> = this.data.vndrId !== undefined && this.mode !== 'create' ? this.api.get(this.data.vndrId) : of(null);
    forkJoin({
      countries: this.api.countries(),
      types: this.api.vendorTypes(),
      terms: this.api.terms(),
      options: this.mode === 'create' ? of(NO_OPTIONS) : this.api.options().pipe(catchError(() => of(NO_OPTIONS))),
      record: record$,
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ countries, types, terms, options, record }) => {
          this.countries.set(countries);
          this.vendorTypes.set(types);
          this.terms.set(terms);
          this.options.set(options);
          this.initialize(record);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This vendor no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The vendor could not be loaded. Try again.'));
          }
        },
      });
  }

  private initialize(record: VendorDto | null): void {
    this.record.set(record);
    this.form.reset(undefined, { emitEvent: false });
    // Legacy AddVendor / clearAddress: a new vendor starts with country US and Active checked.
    const code = record ? record.vndrCountry?.trim() : defaultCountry(this.countries());
    const country = countryOf(this.countries(), code);
    this.country.set(country);
    this.form.patchValue(
      record
        ? {
            vndrId: String(record.vndrId),
            vndrName: record.vndrName ?? '',
            vndrTypeCd: record.vndrTypeCd?.trim() ?? '',
            termsCd: record.termsCd?.trim() ?? '',
            vndrAddr1: record.vndrAddr1 ?? '',
            vndrAddr2: record.vndrAddr2 ?? '',
            vndrCountry: code ?? '',
            vndrState: record.vndrState?.trim() ? record.vndrState.trim() : NONE,
            vndrCity: record.vndrCity ?? '',
            vndrZip: formatToMask(record.vndrZip?.trim(), country?.zipMask),
            vndrPhoneNum: formatToMask(record.vndrPhoneNum?.trim(), country?.phoneMask),
            vndrCustId: record.vndrCustId ?? '',
            acctngVndrCd: record.acctngVndrCd ?? '',
            fedTaxId: formatToMask(record.fedTaxId?.trim(), FED_TAX_ID_MASK),
            vndrWebAddr: record.vndrWebAddr ?? '',
            vndrEmail: record.vndrEmail ?? '',
            vndrOrdEmail: record.vndrOrdEmail ?? '',
            activeInd: record.activeInd,
          }
        : { vndrCountry: code, vndrState: NONE, activeInd: 'Y' },
      { emitEvent: false },
    );
    if (code) this.loadStates(code);
    if (this.readOnly) this.form.disable({ emitEvent: false });
    this.form.markAsPristine();
    this.form.markAsUntouched();
    this.form.updateValueAndValidity({ emitEvent: false });
  }

  private loadStates(code: string): void {
    this.states.set([]);
    this.api
      .states(code)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (states) => {
          if (this.form.controls.vndrCountry.value === code) this.states.set(states);
        },
        error: () => undefined,
      });
  }

  errorOf(name: ControlName, label: string): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return `${label} is required.`;
    if (errors['maxlength']) return `${label} can have at most ${(errors['maxlength'] as { requiredLength: number }).requiredLength} characters.`;
    if (errors['zipMask']) return `Zip must match ${this.zipMask()}.`;
    if (errors['zipLength']) return 'Zip can have at most 9 characters.';
    if (errors['phoneMask']) return `Phone number must match ${this.phoneMask()}.`;
    if (errors['fedTaxId']) return `Enter the federal tax ID as ${FED_TAX_ID_MASK} (digits only).`;
    if (errors['email']) return `Invalid email address: ${errors['email'] as string}.`;
    return null;
  }

  /** The legacy text boxes are CharacterCasing.Upper. */
  toUpper(event: Event, name: UpperControl): void {
    const input = event.target as HTMLInputElement;
    const start = input.selectionStart;
    const end = input.selectionEnd;
    const value = input.value.toUpperCase();
    if (value !== input.value) {
      input.value = value;
      input.setSelectionRange(start, end);
    }
    this.form.controls[name].setValue(value);
  }

  setSelect(name: 'vndrTypeCd' | 'termsCd' | 'vndrState', value: string): void {
    const control = this.form.controls[name];
    if (control.value === value) return;
    control.setValue(value);
    control.markAsDirty();
    control.markAsTouched();
  }

  /** Changing the country changes the zip and phone masks and the state list (legacy address control). */
  setCountryValue(code: string): void {
    const country = this.form.controls.vndrCountry;
    if (country.value === code) return;
    country.setValue(code);
    country.markAsDirty();
    this.country.set(countryOf(this.countries(), code));
    this.form.controls.vndrState.setValue(NONE);
    this.loadStates(code);
    this.form.controls.vndrZip.updateValueAndValidity();
    this.form.controls.vndrPhoneNum.updateValueAndValidity();
  }

  openContacts(): void {
    const record = this.record();
    if (!record || !this.canOpenContacts()) return;
    this.dialogs.open<void, VendorContactsDialogData>(VendorContactsDialogComponent, {
      data: { vndrId: record.vndrId, vndrName: record.vndrName, permission: this.options().contactPermission },
      size: 'xl',
      ariaLabel: 'Vendor Contacts',
    });
  }

  openEmployees(): void {
    const record = this.record();
    if (!record || !this.canOpenEmployees()) return;
    this.dialogs.open<void, VendorEmployeesDialogData>(VendorEmployeesDialogComponent, {
      data: { vndrId: record.vndrId, vndrName: record.vndrName, permission: this.options().employeePermission },
      size: 'lg',
      ariaLabel: 'Vendor Employees',
    });
  }

  requestClose(): void {
    if (this.readOnly || !this.form.dirty) {
      this.dialogRef.close();
      return;
    }
    this.confirmations
      .confirm({ title: 'Discard changes?', message: DISCARD_CHANGES_MESSAGE, confirmLabel: 'Discard', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.dialogRef.close());
  }

  save(): void {
    if (this.saving() || this.readOnly || this.loading()) return;
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      this.formError.set('Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    const payload = this.buildPayload();
    const record = this.record();
    this.saving.set(true);
    this.conflict.set(false);
    const request: Observable<VendorDto> =
      this.mode === 'create' || !record ? this.api.create(payload) : this.api.update(record.vndrId, { ...payload, rowVersion: record.rowVersion });
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success('Vendor record saved.');
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /** The request body: text trimmed, the legacy upper-case fields upper-cased, "NONE" and blanks as null, masks without literals. */
  buildPayload(): VendorCreateRequest {
    const v = this.form.getRawValue();
    const upper = (value: string): string => value.toUpperCase().trim();
    return {
      vndrName: upper(v.vndrName),
      vndrTypeCd: v.vndrTypeCd.trim(),
      termsCd: v.termsCd.trim(),
      vndrAddr1: trimmedOrNull(upper(v.vndrAddr1)),
      vndrAddr2: trimmedOrNull(upper(v.vndrAddr2)),
      vndrCity: trimmedOrNull(upper(v.vndrCity)),
      vndrState: v.vndrState === NONE ? null : trimmedOrNull(v.vndrState),
      vndrZip: upper(removeMaskLiterals(v.vndrZip, this.zipMask())),
      vndrPhoneNum: v.vndrPhoneNum.trim(),
      vndrCountry: v.vndrCountry,
      vndrCustId: trimmedOrNull(upper(v.vndrCustId)),
      acctngVndrCd: trimmedOrNull(upper(v.acctngVndrCd)),
      fedTaxId: trimmedOrNull(removeMaskLiterals(v.fedTaxId, FED_TAX_ID_MASK)),
      vndrWebAddr: trimmedOrNull(v.vndrWebAddr),
      vndrEmail: trimmedOrNull(v.vndrEmail),
      vndrOrdEmail: trimmedOrNull(v.vndrOrdEmail),
      activeInd: (v.activeInd === 'N' ? 'N' : 'Y') as Flag,
    };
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
      this.toasts.warning('This vendor no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'Vendor save failed. Try again.') + reference);
  }

  /** The active options plus the stored code when it is no longer active (legacy shows the stored text). */
  private withCurrent(options: VendorCodeOption[], code: string | null | undefined, description: string | null | undefined): Option[] {
    const list = options.map((o) => ({ value: o.code.trim(), label: o.description }));
    const current = (code ?? '').trim();
    if (current && !list.some((o) => o.value === current)) list.push({ value: current, label: description?.trim() || current });
    return list;
  }

  private zipValidator(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
      const value = String(control.value ?? '');
      const mask = this.country()?.zipMask;
      if (removeMaskLiterals(value, mask).trim().length > 9) return { zipLength: true };
      return matchesMask(value, mask) ? null : { zipMask: true };
    };
  }

  private phoneValidator(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null =>
      matchesMask(String(control.value ?? ''), this.country()?.phoneMask) ? null : { phoneMask: true };
  }
}

/** Legacy "##-#######": up to nine digits; the separator is not stored. */
export function fedTaxIdValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = removeMaskLiterals(String(control.value ?? ''), FED_TAX_ID_MASK).trim();
    return !value || /^\d{1,9}$/.test(value) ? null : { fedTaxId: true };
  };
}
