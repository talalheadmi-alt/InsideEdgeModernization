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
import { SERVER_ERROR_KEY, applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { formatToMask, matchesMask } from '../../../../shared/utils/input-mask';
import { legacyEmailListValidator } from '../../../../shared/utils/legacy-email';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { CITY_IN_ZIP_MESSAGE, cityFor, cleanZip, isZipLookupCountry, phoneMaskOf, siteCountryOf, stateFor, trimmedOrNull, zipShapeError } from '../rules/site-form.rules';
import { SitesApiService } from '../services/sites-api.service';
import {
  Flag,
  SITE_CONTACT_PHONE_TYPES,
  SiteCityOption,
  SiteCodeOption,
  SiteContactDto,
  SiteContactPhoneRequest,
  SiteContactSaveRequest,
  SiteCountryLookup,
  SiteZipLookup,
} from '../models/sites.models';

export interface SiteContactFormDialogData {
  mode: 'create' | 'edit' | 'view';
  siteId: number;
  contactId?: number;
}

export type SiteContactFormDialogResult = { kind: 'saved'; record: SiteContactDto } | { kind: 'missing' };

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
  | 'contactTypeCd'
  | 'titleDesc'
  | 'vndrUserId'
  | 'contactEmailAddr'
  | 'contactAddr1'
  | 'contactAddr2'
  | 'contactCountry'
  | 'contactZip'
  | 'contactCity'
  | 'contactState';
type UpperControl = 'contactFirstName' | 'contactLastName' | 'titleDesc' | 'vndrUserId' | 'contactAddr1' | 'contactAddr2' | 'contactCity' | 'contactState';

/** Legacy AddGridRow: a new phone row takes the first type not used yet (P, then P2, then F). */
export function nextPhoneType(used: readonly string[]): string {
  return SITE_CONTACT_PHONE_TYPES.find((type) => !used.includes(type.value))?.value ?? 'F';
}

/** Legacy ValidateForSave: a phone type is used once per contact. */
export function uniquePhoneTypes(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const types = ((control as FormArray).getRawValue() as { contactPhoneTypeInd: string }[]).map((phone) => phone.contactPhoneTypeInd);
    return new Set(types).size === types.length ? null : { phoneTypeTwice: true };
  };
}

/**
 * Add or edit one site contact and its phone numbers (legacy ContactScreen in SiteContact mode). First and last name,
 * contact type and country are required; an entered zip fits the country and, for the United States, its territories
 * and Canada, gives the city and state like the site address; the e-mail address is a comma separated list; each phone
 * type is used once and every number fills the phone mask of the country; the extension keeps its digits. Text boxes
 * are upper case except the e-mail address. Numbers removed from the list are deleted on save.
 */
@Component({
  selector: 'app-site-contact-form-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, FlagSwitchComponent, FormFieldComponent, InputDirective, ReactiveFormsModule, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './site-contact-form-dialog.component.html',
})
export class SiteContactFormDialogComponent implements OnInit {
  private readonly api = inject(SitesApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<SiteContactFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);
  private lastZipLookup = '';

  readonly data = inject<SiteContactFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly phoneTypes = SITE_CONTACT_PHONE_TYPES;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly lookingUpZip = signal(false);
  readonly record = signal<SiteContactDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly contactTypes = signal<SiteCodeOption[]>([]);
  readonly countries = signal<SiteCountryLookup[]>([]);
  readonly country = signal<SiteCountryLookup | undefined>(undefined);
  readonly cities = signal<SiteCityOption[]>([]);

  readonly phones = new FormArray<PhoneGroup>([], { validators: [uniquePhoneTypes()] });
  readonly form = new FormGroup({
    contactFirstName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(30)] }),
    contactLastName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(30)] }),
    contactTypeCd: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    titleDesc: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(50)] }),
    vndrUserId: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(20)] }),
    contactEmailAddr: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(50), legacyEmailListValidator(',')] }),
    contactAddr1: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    contactAddr2: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    contactCountry: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    contactZip: new FormControl('', { nonNullable: true, validators: [this.zipValidator()] }),
    contactCity: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(35), this.cityValidator()] }),
    contactState: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(3)] }),
    activeInd: new FormControl<string>('Y', { nonNullable: true }),
    phones: this.phones,
  });

  readonly title = computed(() => {
    const record = this.record();
    if (this.mode === 'create') return 'New Site Contact';
    const name = record ? ` ${record.contactId} - ${[record.contactFirstName, record.contactLastName].filter(Boolean).join(' ')}` : '';
    return `${this.mode === 'edit' ? 'Edit' : 'View'} Site Contact${name}`;
  });
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDt));
  readonly zipMask = computed(() => this.country()?.zipMask?.trim() || '');
  readonly phoneMask = computed(() => phoneMaskOf(this.country()));
  readonly zipLookupCountry = computed(() => isZipLookupCountry(this.country()));
  readonly typeOptions = computed(() => {
    const options = this.contactTypes().map((t) => ({ value: t.code.trim(), label: `${t.code.trim()} - ${t.description}` }));
    const current = this.record()?.contactTypeCd?.trim();
    if (current && !options.some((o) => o.value === current)) options.push({ value: current, label: current });
    return options;
  });
  readonly countryOptions = computed(() => this.countries().map((c) => ({ value: c.countryCode.trim(), label: `${c.countryCode.trim()} - ${c.countryName}` })));
  readonly cityOptions = computed(() => this.cities().map((c) => ({ value: c.city, label: c.city })));
  readonly phoneTypeOptions = this.phoneTypes.map((type) => ({ value: type.value, label: type.label }));

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const record$: Observable<SiteContactDto | null> =
      this.data.contactId !== undefined && this.mode !== 'create' ? this.api.contact(this.data.siteId, this.data.contactId) : of(null);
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

  private initialize(record: SiteContactDto | null): void {
    this.record.set(record);
    this.cities.set([]);
    this.phones.clear({ emitEvent: false });
    this.form.reset(undefined, { emitEvent: false });
    // Legacy clearAddress / btnNewContact_Click: a new contact starts with country US and Active checked.
    const code = record?.contactCountry?.trim() || siteCountryOf(this.countries(), 'US')?.countryCode.trim() || this.countries()[0]?.countryCode.trim() || '';
    const country = siteCountryOf(this.countries(), code);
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
            contactAddr1: record.contactAddr1 ?? '',
            contactAddr2: record.contactAddr2 ?? '',
            contactCountry: code,
            contactZip: formatToMask(record.contactZip?.trim(), country?.zipMask),
            contactCity: record.contactCity ?? '',
            contactState: record.contactState?.trim() ?? '',
            activeInd: record.activeInd?.trim() || 'Y',
          }
        : { contactCountry: code, activeInd: 'Y' },
      { emitEvent: false },
    );
    for (const phone of record?.phones ?? []) {
      this.phones.push(
        this.phoneGroup(phone.contactPhoneNumId, phone.contactPhoneTypeInd?.trim(), formatToMask(phone.contactPhoneNum?.trim(), phoneMaskOf(country)), phone.contactPhoneExt?.trim() ?? '', phone.rowVersion),
        { emitEvent: false },
      );
    }
    this.lastZipLookup = record ? this.zipKey() : '';
    if (this.readOnly) this.form.disable({ emitEvent: false });
    this.form.markAsPristine();
    this.form.markAsUntouched();
    this.form.updateValueAndValidity({ emitEvent: false });
  }

  private phoneGroup(id: number, type: string, number: string, extension: string, rowVersion: string | null): PhoneGroup {
    return new FormGroup({
      contactPhoneNumId: new FormControl(id, { nonNullable: true }),
      contactPhoneTypeInd: new FormControl(type, { nonNullable: true, validators: [Validators.required] }),
      contactPhoneNum: new FormControl(number, { nonNullable: true, validators: [Validators.required, this.phoneValidator()] }),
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

  /** Legacy PhExtTextChanged: the extension keeps digits only. */
  onExtensionInput(event: Event, index: number): void {
    const input = event.target as HTMLInputElement;
    const digits = input.value.replace(/\D/g, '');
    if (digits !== input.value) input.value = digits;
    this.phones.at(index).controls.contactPhoneExt.setValue(digits);
  }

  phoneError(index: number): string | null {
    const control = this.phones.at(index).controls.contactPhoneNum;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return 'Phone Number is required.';
    if (errors['phoneMask']) return `Enter a valid phone number. The format for this country is ${this.phoneMask()}.`;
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
    if (errors['zip']) return errors['zip'] as string;
    if (errors['cityInZip']) return CITY_IN_ZIP_MESSAGE;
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

  setType(value: string): void {
    const control = this.form.controls.contactTypeCd;
    if (control.value === value) return;
    control.setValue(value);
    control.markAsDirty();
    control.markAsTouched();
  }

  setCity(value: string): void {
    const city = this.form.controls.contactCity;
    const option = this.cities().find((c) => c.city === value);
    if (city.value !== value) {
      city.setValue(value);
      city.markAsDirty();
    }
    city.markAsTouched();
    if (option) this.setIfChanged('contactState', option.state);
  }

  setCountry(code: string): void {
    const control = this.form.controls.contactCountry;
    if (control.value === code) return;
    control.setValue(code);
    control.markAsDirty();
    this.country.set(siteCountryOf(this.countries(), code));
    for (const name of ['contactZip', 'contactCity', 'contactState'] as const) this.setIfChanged(name, '');
    this.cities.set([]);
    this.lastZipLookup = '';
    this.form.controls.contactZip.updateValueAndValidity();
    this.form.controls.contactCity.updateValueAndValidity();
    for (const group of this.phones.controls) group.controls.contactPhoneNum.updateValueAndValidity();
  }

  /** Legacy AddressControl.LoadZipCode: a changed zip of the United States, a territory or Canada gives the city and state. */
  onZipBlur(): void {
    const control = this.form.controls.contactZip;
    const country = this.country();
    const zip = cleanZip(control.value);
    const key = this.zipKey();
    if (!zip || !country || key === this.lastZipLookup || zipShapeError(zip, country)) return;
    this.lastZipLookup = key;
    if (!isZipLookupCountry(country)) {
      this.cities.set([]);
      return;
    }
    this.lookingUpZip.set(true);
    this.api
      .lookupZip(zip, country.countryCode.trim())
      .pipe(
        finalize(() => this.lookingUpZip.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (lookup) => {
          if (this.zipKey() === key) this.applyZipLookup(lookup);
        },
        error: (error: unknown) => {
          if (this.zipKey() !== key) return;
          const problem = toApiProblem(error);
          this.cities.set([]);
          this.lastZipLookup = '';
          control.setErrors({ ...(control.errors ?? {}), [SERVER_ERROR_KEY]: problem.errors?.['zip']?.[0] ?? problemMessage(problem, 'The zip code could not be checked.') });
          control.markAsTouched();
        },
      });
  }

  private applyZipLookup(lookup: SiteZipLookup): void {
    const city = this.form.controls.contactCity;
    if (lookup.cities.length > 1) {
      this.cities.set(lookup.cities);
      const match = cityFor(lookup.cities, city.value);
      this.setIfChanged('contactCity', match?.city ?? '');
      this.setIfChanged('contactState', match?.state ?? stateFor(lookup.cities));
    } else {
      this.cities.set([]);
      const only = lookup.cities[0];
      if (only) {
        this.setIfChanged('contactCity', only.city);
        this.setIfChanged('contactState', only.state);
      }
    }
    city.markAsTouched();
    city.updateValueAndValidity();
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
    const request: Observable<SiteContactDto> =
      this.mode === 'create' || !record
        ? this.api.createContact(this.data.siteId, payload)
        : this.api.updateContact(this.data.siteId, record.contactId, { ...payload, rowVersion: record.rowVersion });
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success('Site contact saved.');
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /** The request body: upper-case text boxes, blanks as null, the zip without separators. */
  buildPayload(): SiteContactSaveRequest {
    const v = this.form.getRawValue();
    const upper = (value: string): string => value.toUpperCase().trim();
    const phones: SiteContactPhoneRequest[] = v.phones.map((phone) => ({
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
      contactAddr1: trimmedOrNull(upper(v.contactAddr1)),
      contactAddr2: trimmedOrNull(upper(v.contactAddr2)),
      contactCity: trimmedOrNull(upper(v.contactCity)),
      contactState: trimmedOrNull(upper(v.contactState)),
      contactZip: trimmedOrNull(cleanZip(v.contactZip)),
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

  private setIfChanged(name: 'contactZip' | 'contactCity' | 'contactState', value: string): void {
    const control = this.form.controls[name];
    if (control.value === value) return;
    control.setValue(value);
    control.markAsDirty();
  }

  private zipKey(): string {
    return `${this.form.controls.contactCountry.value.trim().toUpperCase()}|${cleanZip(this.form.controls.contactZip.value)}`;
  }

  private zipValidator(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
      const message = zipShapeError(String(control.value ?? ''), this.country());
      return message ? { zip: message } : null;
    };
  }

  private cityValidator(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
      const cities = this.cities();
      return cities.length > 1 && !cityFor(cities, String(control.value ?? '')) ? { cityInZip: true } : null;
    };
  }

  private phoneValidator(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null =>
      matchesMask(String(control.value ?? ''), phoneMaskOf(this.country())) ? null : { phoneMask: true };
  }
}
