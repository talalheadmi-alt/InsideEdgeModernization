import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormArray, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Observable, filter, finalize, forkJoin, of } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { FlagSwitchComponent } from '../../../../shared/components/form/flag-switch/flag-switch.component';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { formatToMask, matchesMask, removeMaskLiterals } from '../../../../shared/utils/input-mask';
import { legacyEmailListValidator } from '../../../../shared/utils/legacy-email';
import { NONE, countryOf, defaultCountry, formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { VendorsApiService } from '../services/vendors-api.service';
import {
  CONTACT_PHONE_TYPES,
  Flag,
  VendorCodeOption,
  VendorContactDto,
  VendorContactPhoneRequest,
  VendorContactSaveRequest,
  VendorCountryLookup,
  VendorStateLookup,
} from '../models/vendors.models';

export interface VendorContactFormDialogData {
  mode: 'create' | 'edit' | 'view';
  vndrId: number;
  contactId?: number;
}

export type VendorContactFormDialogResult = { kind: 'saved'; record: VendorContactDto } | { kind: 'missing' };

/** Legacy message 181 (the same phone type twice). */
export const PHONE_TYPE_TWICE_MESSAGE = 'More than one record cannot be saved with the same Phone Type.';
const CONFLICT_MESSAGE = 'This contact was changed by another user after you opened it. Reload it to see the changes, then save again.';
const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';

type PhoneGroup = FormGroup<{
  contactPhoneNumId: FormControl<number>;
  contactPhoneTypeInd: FormControl<string>;
  contactPhoneNum: FormControl<string>;
  contactPhoneExt: FormControl<string>;
  rowVersion: FormControl<string | null>;
}>;

type TextControl =
  | 'contactFirstName'
  | 'contactLastName'
  | 'titleDesc'
  | 'vndrUserId'
  | 'contactEmailAddr'
  | 'contactEmailAddrExternal'
  | 'contactAddr1'
  | 'contactAddr2'
  | 'contactCity'
  | 'contactZip'
  | 'contactTypeCd'
  | 'contactCountry';
type UpperControl = 'contactFirstName' | 'contactLastName' | 'titleDesc' | 'vndrUserId' | 'contactAddr1' | 'contactAddr2' | 'contactCity';

function trimmedOrNull(value: string | null | undefined): string | null {
  const text = (value ?? '').trim();
  return text ? text : null;
}

/** Legacy ContactScreen: a new phone row takes the first type not used yet (P, then P2, then F). */
export function nextPhoneType(used: readonly string[]): string {
  return CONTACT_PHONE_TYPES.find((type) => !used.includes(type.value))?.value ?? 'F';
}

/**
 * Add or edit one vendor contact and its phone numbers (legacy ContactScreen in VendorContact mode). First and last
 * name, contact type and country are required; an entered zip fills the zip mask; each phone type is used once and
 * every number fills the phone mask of the country. Numbers removed from the list are deleted on save.
 */
@Component({
  selector: 'app-vendor-contact-form-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, FlagSwitchComponent, FormFieldComponent, InputDirective, ReactiveFormsModule, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './vendor-contact-form-dialog.component.html',
})
export class VendorContactFormDialogComponent implements OnInit {
  private readonly api = inject(VendorsApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<VendorContactFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<VendorContactFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly phoneTypes = CONTACT_PHONE_TYPES;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly record = signal<VendorContactDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly contactTypes = signal<VendorCodeOption[]>([]);
  readonly countries = signal<VendorCountryLookup[]>([]);
  readonly states = signal<VendorStateLookup[]>([]);
  private readonly country = signal<VendorCountryLookup | undefined>(undefined);

  readonly phones = new FormArray<PhoneGroup>([], { validators: [uniquePhoneTypes()] });
  readonly form = new FormGroup({
    contactFirstName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(30)] }),
    contactLastName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(30)] }),
    contactTypeCd: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    titleDesc: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(50)] }),
    vndrUserId: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(20)] }),
    contactEmailAddr: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(50), legacyEmailListValidator(',')] }),
    contactEmailAddrExternal: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(50), legacyEmailListValidator(',')] }),
    contactAddr1: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    contactAddr2: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    contactCountry: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    contactState: new FormControl(NONE, { nonNullable: true }),
    contactCity: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(35)] }),
    contactZip: new FormControl('', { nonNullable: true, validators: [this.zipValidator()] }),
    activeInd: new FormControl<string>('Y', { nonNullable: true }),
    phones: this.phones,
  });

  readonly title = computed(() => {
    const record = this.record();
    if (this.mode === 'create') return 'New Vendor Contact';
    const name = record ? ` ${record.contactId} - ${[record.contactFirstName, record.contactLastName].filter(Boolean).join(' ')}` : '';
    return `${this.mode === 'edit' ? 'Edit' : 'View'} Vendor Contact${name}`;
  });
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDt));
  readonly zipMask = computed(() => this.country()?.zipMask?.trim() || '');
  readonly phoneMask = computed(() => this.country()?.phoneMask?.trim() || '');
  readonly typeOptions = computed(() => {
    const options = this.contactTypes().map((t) => ({ value: t.code.trim(), label: `${t.code.trim()} - ${t.description}` }));
    const current = this.record()?.contactTypeCd?.trim();
    if (current && !options.some((o) => o.value === current)) options.push({ value: current, label: current });
    return options;
  });
  readonly countryOptions = computed(() => this.countries().map((c) => ({ value: c.countryCode, label: `${c.countryCode} - ${c.countryName}` })));
  readonly stateOptions = computed(() => [
    { value: NONE, label: 'NONE' },
    ...this.states().map((s) => ({ value: s.stateCode, label: `${s.stateCode} - ${s.stateName}` })),
  ]);
  readonly phoneTypeOptions = this.phoneTypes.map((type) => ({ value: type.value, label: type.label }));

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const record$: Observable<VendorContactDto | null> =
      this.data.contactId !== undefined && this.mode !== 'create' ? this.api.contact(this.data.vndrId, this.data.contactId) : of(null);
    forkJoin({ countries: this.api.countries(), types: this.api.contactTypes(), record: record$ })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ countries, types, record }) => {
          this.countries.set(countries);
          this.contactTypes.set(types);
          this.initialize(record);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This contact no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The contact could not be loaded. Try again.'));
          }
        },
      });
  }

  private initialize(record: VendorContactDto | null): void {
    this.record.set(record);
    this.phones.clear({ emitEvent: false });
    this.form.reset(undefined, { emitEvent: false });
    const code = record ? record.contactCountry?.trim() : defaultCountry(this.countries());
    const country = countryOf(this.countries(), code);
    this.country.set(country);
    this.form.patchValue(
      record
        ? {
            contactFirstName: record.contactFirstName ?? '',
            contactLastName: record.contactLastName ?? '',
            contactTypeCd: record.contactTypeCd?.trim() ?? '',
            titleDesc: record.titleDesc ?? '',
            vndrUserId: record.vndrUserId ?? '',
            contactEmailAddr: record.contactEmailAddr ?? '',
            contactEmailAddrExternal: record.contactEmailAddrExternal ?? '',
            contactAddr1: record.contactAddr1 ?? '',
            contactAddr2: record.contactAddr2 ?? '',
            contactCountry: code ?? '',
            contactState: record.contactState?.trim() ? record.contactState.trim() : NONE,
            contactCity: record.contactCity ?? '',
            contactZip: formatToMask(record.contactZip?.trim(), country?.zipMask),
            activeInd: record.activeInd,
          }
        : { contactCountry: code, contactState: NONE, activeInd: 'Y' },
      { emitEvent: false },
    );
    for (const phone of record?.phones ?? []) {
      this.phones.push(
        this.phoneGroup(phone.contactPhoneNumId, phone.contactPhoneTypeInd?.trim(), formatToMask(phone.contactPhoneNum?.trim(), country?.phoneMask), phone.contactPhoneExt ?? '', phone.rowVersion),
        { emitEvent: false },
      );
    }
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
          if (this.form.controls.contactCountry.value === code) this.states.set(states);
        },
        error: () => undefined,
      });
  }

  private phoneGroup(id: number, type: string, number: string, extension: string, rowVersion: string | null): PhoneGroup {
    return new FormGroup({
      contactPhoneNumId: new FormControl(id, { nonNullable: true }),
      contactPhoneTypeInd: new FormControl(type, { nonNullable: true, validators: [Validators.required] }),
      contactPhoneNum: new FormControl(number, { nonNullable: true, validators: [Validators.required, Validators.maxLength(20), this.phoneValidator()] }),
      contactPhoneExt: new FormControl(extension, { nonNullable: true, validators: [Validators.maxLength(10)] }),
      rowVersion: new FormControl<string | null>(rowVersion),
    });
  }

  addPhone(): void {
    if (this.readOnly) return;
    const used = this.phones.controls.map((group) => group.controls.contactPhoneTypeInd.value);
    this.phones.push(this.phoneGroup(0, nextPhoneType(used), '', '', null));
    this.phones.markAsDirty();
  }

  removePhone(index: number): void {
    if (this.readOnly) return;
    this.phones.removeAt(index);
    this.phones.markAsDirty();
  }

  setPhoneType(index: number, value: string): void {
    const control = this.phones.at(index).controls.contactPhoneTypeInd;
    control.setValue(value);
    control.markAsDirty();
    this.phones.updateValueAndValidity();
  }

  phoneError(index: number): string | null {
    const control = this.phones.at(index).controls.contactPhoneNum;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return 'Phone Number is required.';
    if (errors['maxlength']) return 'Phone Number can have at most 20 characters.';
    if (errors['phoneMask']) return `Phone number must match ${this.phoneMask()}.`;
    return null;
  }

  phonesError(): string | null {
    return this.phones.errors?.['phoneTypeTwice'] ? PHONE_TYPE_TWICE_MESSAGE : null;
  }

  errorOf(name: TextControl, label: string): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return `${label} is required.`;
    if (errors['maxlength']) return `${label} can have at most ${(errors['maxlength'] as { requiredLength: number }).requiredLength} characters.`;
    if (errors['zipMask']) return `Zip must match ${this.zipMask()}.`;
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

  setSelect(name: 'contactTypeCd' | 'contactState', value: string): void {
    const control = this.form.controls[name];
    if (control.value === value) return;
    control.setValue(value);
    control.markAsDirty();
    control.markAsTouched();
  }

  setCountryValue(code: string): void {
    const country = this.form.controls.contactCountry;
    if (country.value === code) return;
    country.setValue(code);
    country.markAsDirty();
    this.country.set(countryOf(this.countries(), code));
    this.form.controls.contactState.setValue(NONE);
    this.loadStates(code);
    this.form.controls.contactZip.updateValueAndValidity();
    for (const group of this.phones.controls) group.controls.contactPhoneNum.updateValueAndValidity();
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
      this.formError.set(this.phonesError() ?? 'Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    const payload = this.buildPayload();
    const record = this.record();
    this.saving.set(true);
    this.conflict.set(false);
    const request: Observable<VendorContactDto> =
      this.mode === 'create' || !record
        ? this.api.createContact(this.data.vndrId, payload)
        : this.api.updateContact(this.data.vndrId, record.contactId, { ...payload, rowVersion: record.rowVersion });
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success('Contact saved.');
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /** The request body: upper-case text boxes, blanks and "NONE" as null, the zip without the mask literals. */
  buildPayload(): VendorContactSaveRequest {
    const v = this.form.getRawValue();
    const upper = (value: string): string => value.toUpperCase().trim();
    const phones: VendorContactPhoneRequest[] = v.phones.map((phone) => ({
      contactPhoneNumId: phone.contactPhoneNumId,
      contactPhoneTypeInd: phone.contactPhoneTypeInd,
      contactPhoneNum: phone.contactPhoneNum.trim(),
      contactPhoneExt: trimmedOrNull(phone.contactPhoneExt),
      rowVersion: phone.contactPhoneNumId > 0 ? phone.rowVersion : null,
    }));
    return {
      contactFirstName: upper(v.contactFirstName),
      contactLastName: upper(v.contactLastName),
      contactTypeCd: v.contactTypeCd,
      titleDesc: trimmedOrNull(upper(v.titleDesc)),
      vndrUserId: trimmedOrNull(upper(v.vndrUserId)),
      contactEmailAddr: trimmedOrNull(v.contactEmailAddr),
      contactEmailAddrExternal: trimmedOrNull(v.contactEmailAddrExternal),
      contactAddr1: trimmedOrNull(upper(v.contactAddr1)),
      contactAddr2: trimmedOrNull(upper(v.contactAddr2)),
      contactCity: trimmedOrNull(upper(v.contactCity)),
      contactState: v.contactState === NONE ? null : trimmedOrNull(v.contactState),
      contactZip: trimmedOrNull(upper(removeMaskLiterals(v.contactZip, this.zipMask()))),
      contactCountry: v.contactCountry,
      activeInd: (v.activeInd === 'N' ? 'N' : 'Y') as Flag,
      rowVersion: null,
      phones,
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
      this.toasts.warning('This contact no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    this.formError.set(problemMessage(problem, 'Contact save failed. Try again.'));
  }

  private zipValidator(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
      const value = String(control.value ?? '');
      return !value.trim() || matchesMask(value, this.country()?.zipMask) ? null : { zipMask: true };
    };
  }

  private phoneValidator(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null =>
      matchesMask(String(control.value ?? ''), this.country()?.phoneMask) ? null : { phoneMask: true };
  }
}

/** Legacy ValidateForSave: a phone type is used once per contact. */
export function uniquePhoneTypes(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const types = ((control as FormArray).getRawValue() as { contactPhoneTypeInd: string }[]).map((phone) => phone.contactPhoneTypeInd);
    return new Set(types).size === types.length ? null : { phoneTypeTwice: true };
  };
}
