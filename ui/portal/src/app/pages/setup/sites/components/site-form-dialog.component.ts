import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Observable, catchError, filter, finalize, forkJoin, map, of, switchMap } from 'rxjs';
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
import { TextareaDirective } from '../../../../shared/components/ui/textarea/textarea.directive';
import { SERVER_ERROR_KEY, applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { formatToMask, matchesMask } from '../../../../shared/utils/input-mask';
import { ANGLE_BRACKETS_MESSAGE, NONE, formatLegacyDateTime, hasAngleBrackets } from '../../warehouses/rules/warehouse-form.rules';
import {
  CITY_IN_ZIP_MESSAGE,
  CODE_CHARACTERS_MESSAGE,
  LOCATION_SPACES_MESSAGE,
  cityFor,
  cleanZip,
  isZipLookupCountry,
  locationCodeValidator,
  normalizeIncidentEmails,
  phoneMaskOf,
  siteCodeValidator,
  siteCountryOf,
  stateFor,
  trimmedOrNull,
  zipShapeError,
} from '../rules/site-form.rules';
import { SiteCommentsDialogComponent, SiteCommentsDialogData } from './site-comments-dialog.component';
import { SiteContactsDialogComponent, SiteContactsDialogData } from './site-contacts-dialog.component';
import { SiteHistoryDialogComponent, SiteHistoryDialogData } from './site-history-dialog.component';
import { SitesApiService } from '../services/sites-api.service';
import {
  Flag,
  SiteCityOption,
  SiteClientCodes,
  SiteClientOption,
  SiteCountryLookup,
  SiteDto,
  SiteOptions,
  SiteSaveRequest,
  SiteZipLookup,
} from '../models/sites.models';

export type SiteDialogMode = 'create' | 'edit' | 'view';

export interface SiteFormDialogData {
  mode: SiteDialogMode;
  siteId?: number;
}

export type SiteFormDialogResult = { kind: 'saved'; record: SiteDto } | { kind: 'missing' };

export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
export const LOCKED_READ_ONLY_MESSAGE = 'This site is locked. Only users with the Edit Locked Sites permission can change it.';
export const LOCKED_UNLOCK_MESSAGE = 'This site is locked, so its fields cannot be changed. Clear Locked and save to unlock it.';
export const INCIDENT_EMAILS_MAX_LENGTH = 200;
const CONFLICT_MESSAGE = 'This site was changed by another user after you opened it. Reload it to see the changes, then save again.';
const NO_OPTIONS: SiteOptions = { editLockedSitesPermission: 'None' };
const NO_CODES: SiteClientCodes = { statuses: [], types: [], businesses: [] };

type ControlName =
  | 'siteName'
  | 'siteAddr1'
  | 'siteAddr2'
  | 'siteCountry'
  | 'siteZip'
  | 'siteCity'
  | 'siteState'
  | 'sitePhoneNum'
  | 'storeNum'
  | 'custSiteCd'
  | 'nickname'
  | 'statusCd'
  | 'siteTypeCd'
  | 'siteBusinessId'
  | 'clientUid'
  | 'caLocationCd'
  | 'incidentEmails'
  | 'siteLockedInd';
type UpperControl = 'siteName' | 'siteAddr1' | 'siteAddr2' | 'siteCity' | 'siteState' | 'storeNum' | 'custSiteCd' | 'nickname' | 'caLocationCd';
type Option = { value: string; label: string };

function noAngleBrackets(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => (hasAngleBrackets(control.value) ? { angleBrackets: true } : null);
}

/** The incident e-mails as the legacy box stores them ("a, b") fit site_client.incident_emails. */
function incidentEmailsValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null =>
    (normalizeIncidentEmails(String(control.value ?? ''))?.length ?? 0) > INCIDENT_EMAILS_MAX_LENGTH
      ? { maxlength: { requiredLength: INCIDENT_EMAILS_MAX_LENGTH } }
      : null;
}

/**
 * Add or edit one site (legacy SitesMaint.cs: the Site Information group and the address control). Fields, captions
 * and rules of the legacy screen: Site Name, Address 1, Zip Code, Country, Site Status and Site Type are required; text
 * boxes are upper case; the zip of the United States, its territories and Canada is looked up and gives the city and
 * state (a zip with several cities needs one of them) and shows the Region and Zone; an entered phone fills the phone
 * mask of the country; the statuses, types and client banners come from the Assigned Client (a client change selects
 * its defaults); Client Banner, Location Code and Incident Emails need a client; Locked needs the sub-form permission
 * "Edit Locked Sites" and a locked site is read-only (those users can only unlock it). A new site starts with country
 * US, Active checked, Locked cleared and the default status and type. An existing site opens its Site Contacts, Site
 * Comments and Site History popups.
 */
@Component({
  selector: 'app-site-form-dialog',
  imports: [
    AlertComponent,
    ButtonComponent,
    DialogShellComponent,
    FlagSwitchComponent,
    FormFieldComponent,
    InputDirective,
    ReactiveFormsModule,
    SelectFieldComponent,
    SpinnerComponent,
    TextareaDirective,
  ],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './site-form-dialog.component.html',
})
export class SiteFormDialogComponent implements OnInit {
  private readonly api = inject(SitesApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogs = inject(DialogService);
  private readonly dialogRef = inject<DialogRef<SiteFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);
  /** "country|zip" of the last zip lookup: leaving the zip box without a change does not look it up again. */
  private lastZipLookup = '';

  readonly data = inject<SiteFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly lockedReadOnlyMessage = LOCKED_READ_ONLY_MESSAGE;
  readonly lockedUnlockMessage = LOCKED_UNLOCK_MESSAGE;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly loadingCodes = signal(false);
  readonly lookingUpZip = signal(false);
  readonly record = signal<SiteDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly countries = signal<SiteCountryLookup[]>([]);
  readonly clients = signal<SiteClientOption[]>([]);
  readonly codes = signal<SiteClientCodes>(NO_CODES);
  readonly options = signal<SiteOptions>(NO_OPTIONS);
  readonly country = signal<SiteCountryLookup | undefined>(undefined);
  /** The cities of a zip with several cities (legacy cmbCity); empty otherwise. */
  readonly cities = signal<SiteCityOption[]>([]);
  readonly clientUid = signal<string>(NONE);
  readonly regionText = signal('');
  readonly zoneText = signal('');

  readonly form = new FormGroup({
    siteName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(50), noAngleBrackets()] }),
    siteAddr1: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100), noAngleBrackets()] }),
    siteAddr2: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100), noAngleBrackets()] }),
    siteCountry: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    siteZip: new FormControl('', { nonNullable: true, validators: [Validators.required, this.zipValidator()] }),
    siteCity: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(35), noAngleBrackets(), this.cityValidator()] }),
    siteState: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(3), noAngleBrackets()] }),
    sitePhoneNum: new FormControl('', { nonNullable: true, validators: [this.phoneValidator()] }),
    storeNum: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(15), siteCodeValidator()] }),
    custSiteCd: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(20), siteCodeValidator()] }),
    nickname: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(50), noAngleBrackets()] }),
    statusCd: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    siteTypeCd: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    siteBusinessId: new FormControl(NONE, { nonNullable: true }),
    clientUid: new FormControl(NONE, { nonNullable: true }),
    caLocationCd: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(50), locationCodeValidator()] }),
    incidentEmails: new FormControl('', { nonNullable: true, validators: [incidentEmailsValidator()] }),
    activeInd: new FormControl<string>('Y', { nonNullable: true }),
    siteLockedInd: new FormControl<string>('N', { nonNullable: true }),
  });

  readonly locked = computed(() => (this.record()?.siteLockedInd ?? '').trim().toUpperCase() === 'Y');
  /** Legacy GetSubFormPermission("Sites", "Edit Locked Sites") = U enables the Locked check box. */
  readonly canEditLocked = computed(() => this.mode !== 'view' && this.options().editLockedSitesPermission === 'Update');
  /** Nothing can be saved: View permission, or a locked site without Edit Locked Sites. */
  readonly readOnly = computed(() => this.mode === 'view' || (this.locked() && !this.canEditLocked()));
  /** A locked site opened with Edit Locked Sites: only Locked can change (legacy DisableGroupbox). */
  readonly lockedOnly = computed(() => !this.readOnly() && this.locked());
  readonly fieldsLocked = computed(() => this.readOnly() || this.lockedOnly());
  readonly hasClient = computed(() => this.clientUid() !== NONE);
  readonly zipLookupCountry = computed(() => isZipLookupCountry(this.country()));
  readonly zipMask = computed(() => this.country()?.zipMask?.trim() || '');
  readonly phoneMask = computed(() => phoneMaskOf(this.country()));
  readonly title = computed(() => {
    const record = this.record();
    if (this.mode === 'create') return 'New Site';
    const name = record ? ` ${record.siteId} - ${record.siteName}` : '';
    return `${this.readOnly() ? 'View' : 'Edit'} Site${name}`;
  });
  readonly countryOptions = computed<Option[]>(() => this.countries().map((c) => ({ value: c.countryCode.trim(), label: `${c.countryCode.trim()} - ${c.countryName}` })));
  readonly clientOptions = computed<Option[]>(() => {
    const list: Option[] = [
      { value: NONE, label: 'NONE' },
      ...this.clients().map((client) => ({ value: client.clientUid.trim(), label: `${client.clientName ?? client.clientUid} (${client.clientUid.trim()})` })),
    ];
    const record = this.record();
    const stored = record?.clientUid?.trim();
    if (stored && !list.some((option) => option.value === stored)) {
      list.push({ value: stored, label: `${record?.clientName ?? stored} (${stored}) - not active` });
    }
    return list;
  });
  readonly statusOptions = computed<Option[]>(() => this.codes().statuses.map((s) => ({ value: s.code.trim(), label: s.description })));
  readonly typeOptions = computed<Option[]>(() => this.codes().types.map((t) => ({ value: t.code.trim(), label: t.description })));
  readonly businessOptions = computed<Option[]>(() => [
    { value: NONE, label: 'NONE' },
    ...this.codes().businesses.map((b) => ({ value: String(b.siteBusinessId), label: b.description })),
  ]);
  readonly cityOptions = computed<Option[]>(() => this.cities().map((c) => ({ value: c.city, label: c.city })));
  readonly enteredBy = computed(() => this.record()?.enteredByName ?? '');
  readonly enteredDate = computed(() => formatLegacyDateTime(this.record()?.createdDt));
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDt));
  readonly latitude = computed(() => this.record()?.latitude ?? '');
  readonly longitude = computed(() => this.record()?.longitude ?? '');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const record$: Observable<SiteDto | null> = this.data.siteId !== undefined && this.mode !== 'create' ? this.api.get(this.data.siteId) : of(null);
    forkJoin({
      countries: this.api.countries(),
      clients: this.api.clients().pipe(catchError(() => of<SiteClientOption[]>([]))),
      options: this.api.options().pipe(catchError(() => of(NO_OPTIONS))),
      record: record$,
    })
      .pipe(
        switchMap((loaded) => this.api.clientCodes(loaded.record?.clientUid).pipe(map((codes) => ({ ...loaded, codes })))),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ countries, clients, options, record, codes }) => {
          this.countries.set(countries);
          this.clients.set(clients);
          this.options.set(options);
          this.initialize(record, codes);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This site no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The site could not be loaded. Try again.'));
          }
        },
      });
  }

  private initialize(record: SiteDto | null, codes: SiteClientCodes): void {
    this.record.set(record);
    this.codes.set(codes);
    this.cities.set([]);
    this.form.enable({ emitEvent: false });
    this.form.reset(undefined, { emitEvent: false });
    // Legacy clearAddress / btnNew_Click: a new site starts with country US.
    const code = record?.siteCountry?.trim() || siteCountryOf(this.countries(), 'US')?.countryCode.trim() || this.countries()[0]?.countryCode.trim() || '';
    const country = siteCountryOf(this.countries(), code);
    this.country.set(country);
    const clientUid = record?.clientUid?.trim() || NONE;
    this.clientUid.set(clientUid);
    const status = (record ? record.statusCd : codes.defaultStatusCd)?.trim() ?? '';
    const type = (record ? record.siteTypeCd : codes.defaultSiteTypeCd)?.trim() ?? '';
    const business = record?.siteBusinessId ? String(record.siteBusinessId) : NONE;
    this.form.patchValue(
      {
        siteName: record?.siteName ?? '',
        siteAddr1: record?.siteAddr1 ?? '',
        siteAddr2: record?.siteAddr2 ?? '',
        siteCountry: code,
        siteZip: formatToMask(record?.siteZip?.trim(), country?.zipMask),
        siteCity: record?.siteCity ?? '',
        siteState: record?.siteState?.trim() ?? '',
        sitePhoneNum: formatToMask(record?.sitePhoneNum?.trim(), phoneMaskOf(country)),
        storeNum: record?.storeNum?.trim() ?? '',
        custSiteCd: record?.custSiteCd ?? '',
        nickname: record?.nickname ?? '',
        // Legacy SetDropDownValue: a stored code that is not in the client's list shows blank and must be chosen again.
        statusCd: codes.statuses.some((s) => s.code.trim() === status) ? status : '',
        siteTypeCd: codes.types.some((t) => t.code.trim() === type) ? type : '',
        siteBusinessId: codes.businesses.some((b) => String(b.siteBusinessId) === business) ? business : NONE,
        clientUid,
        caLocationCd: record?.caLocationCd ?? '',
        incidentEmails: record?.incidentEmails ?? '',
        activeInd: record?.activeInd?.trim() || 'Y',
        siteLockedInd: record?.siteLockedInd?.trim() || 'N',
      },
      { emitEvent: false },
    );
    this.regionText.set(record?.zoneDesc ?? '');
    this.zoneText.set(record?.dispatchZone ? String(record.dispatchZone) : '');
    this.lastZipLookup = record ? this.zipKey() : '';
    this.applyAccess();
    this.form.markAsPristine();
    this.form.markAsUntouched();
    this.form.updateValueAndValidity({ emitEvent: false });
    if (record) this.loadCities(record.siteCity);
  }

  /** Read-only, lock and client rules of the controls (legacy EnableDisableControl calls). */
  private applyAccess(): void {
    const controls = this.form.controls;
    if (this.fieldsLocked()) {
      this.form.disable({ emitEvent: false });
      if (this.lockedOnly()) controls.siteLockedInd.enable({ emitEvent: false });
      return;
    }
    if (!this.canEditLocked()) controls.siteLockedInd.disable({ emitEvent: false });
    if (!this.hasClient()) {
      controls.siteBusinessId.disable({ emitEvent: false });
      controls.caLocationCd.disable({ emitEvent: false });
      controls.incidentEmails.disable({ emitEvent: false });
    }
  }

  /** Legacy AddressControl.LoadControl: a stored zip with several cities shows them in a dropdown. */
  private loadCities(storedCity: string | null | undefined): void {
    const country = this.country();
    const zip = cleanZip(this.form.controls.siteZip.value);
    if (!country || !isZipLookupCountry(country) || !zip || zipShapeError(zip, country)) return;
    const key = this.zipKey();
    this.api
      .lookupZip(zip, country.countryCode.trim())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (lookup) => {
          if (this.zipKey() !== key) return;
          const cities = [...lookup.cities];
          const stored = (storedCity ?? '').trim().toUpperCase();
          if (cities.length > 1 && stored && !cityFor(cities, stored)) cities.push({ city: stored, state: this.form.controls.siteState.value, preferred: false });
          this.cities.set(cities.length > 1 ? cities : []);
          this.form.controls.siteCity.updateValueAndValidity({ emitEvent: false });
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
    if (errors['angleBrackets']) return ANGLE_BRACKETS_MESSAGE;
    if (errors['codeCharacters']) return CODE_CHARACTERS_MESSAGE;
    if (errors['locationSpaces']) return LOCATION_SPACES_MESSAGE;
    if (errors['zip']) return errors['zip'] as string;
    if (errors['phoneMask']) return `Enter a valid phone number. The format for this country is ${this.phoneMask()}.`;
    if (errors['cityInZip']) return CITY_IN_ZIP_MESSAGE;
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

  setSelect(name: 'statusCd' | 'siteTypeCd' | 'siteBusinessId', value: string): void {
    const control = this.form.controls[name];
    if (control.value === value) return;
    control.setValue(value);
    control.markAsDirty();
    control.markAsTouched();
  }

  /** Legacy cmbCity_SelectedIndexChanged: the chosen city gives the state. */
  setCity(value: string): void {
    const city = this.form.controls.siteCity;
    const option = this.cities().find((c) => c.city === value);
    if (city.value !== value) {
      city.setValue(value);
      city.markAsDirty();
    }
    city.markAsTouched();
    if (option) this.setIfChanged('siteState', option.state);
  }

  /** Legacy address control: another country changes the masks and clears the zip, city and state. */
  setCountry(code: string): void {
    const control = this.form.controls.siteCountry;
    if (control.value === code) return;
    control.setValue(code);
    control.markAsDirty();
    this.country.set(siteCountryOf(this.countries(), code));
    for (const name of ['siteZip', 'siteCity', 'siteState'] as const) this.setIfChanged(name, '');
    this.cities.set([]);
    this.regionText.set('');
    this.zoneText.set('');
    this.lastZipLookup = '';
    this.form.controls.siteZip.updateValueAndValidity();
    this.form.controls.sitePhoneNum.updateValueAndValidity();
    this.form.controls.siteCity.updateValueAndValidity();
  }

  /**
   * Legacy mcmbCherwellClient_SelectedIndexChanged: the client's statuses, types and banners replace the lists and its
   * defaults are selected; Client Banner, Location Code and Incident Emails need a client.
   */
  setClient(uid: string): void {
    const controls = this.form.controls;
    if (controls.clientUid.value === uid) return;
    controls.clientUid.setValue(uid);
    controls.clientUid.markAsDirty();
    this.clientUid.set(uid);
    controls.siteBusinessId.setValue(NONE);
    const dependent = [controls.siteBusinessId, controls.caLocationCd, controls.incidentEmails];
    if (uid === NONE) {
      controls.caLocationCd.setValue('');
      controls.incidentEmails.setValue('');
      dependent.forEach((control) => control.disable());
    } else {
      dependent.forEach((control) => control.enable());
    }
    this.loadingCodes.set(true);
    this.api
      .clientCodes(uid === NONE ? null : uid)
      .pipe(
        finalize(() => this.loadingCodes.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (codes) => {
          if (this.clientUid() !== uid) return;
          this.codes.set(codes);
          this.setIfChanged('statusCd', codes.defaultStatusCd?.trim() ?? '');
          this.setIfChanged('siteTypeCd', codes.defaultSiteTypeCd?.trim() ?? '');
        },
        error: (error: unknown) => this.formError.set(problemMessage(toApiProblem(error), 'The lists of the client could not be loaded.')),
      });
  }

  /** Legacy zipLeave / AddressControl.LoadZipCode: a changed zip is looked up for its cities, Region and Zone. */
  onZipBlur(): void {
    const control = this.form.controls.siteZip;
    const country = this.country();
    const zip = cleanZip(control.value);
    const key = this.zipKey();
    if (!zip || !country || key === this.lastZipLookup || zipShapeError(zip, country)) return;
    this.lastZipLookup = key;
    if (!isZipLookupCountry(country)) {
      this.cities.set([]);
      this.regionText.set('');
      this.zoneText.set('');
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
          const message = problem.errors?.['zip']?.[0] ?? problemMessage(problem, 'The zip code could not be checked.');
          this.cities.set([]);
          this.lastZipLookup = '';
          control.setErrors({ ...(control.errors ?? {}), [SERVER_ERROR_KEY]: message });
          control.markAsTouched();
        },
      });
  }

  private applyZipLookup(lookup: SiteZipLookup): void {
    this.regionText.set(lookup.zoneDesc ?? '');
    this.zoneText.set(lookup.dispatchZone ? String(lookup.dispatchZone) : '');
    const city = this.form.controls.siteCity;
    if (lookup.cities.length > 1) {
      this.cities.set(lookup.cities);
      const match = cityFor(lookup.cities, city.value);
      this.setIfChanged('siteCity', match?.city ?? '');
      this.setIfChanged('siteState', match?.state ?? stateFor(lookup.cities));
    } else {
      this.cities.set([]);
      const only = lookup.cities[0];
      if (only) {
        this.setIfChanged('siteCity', only.city);
        this.setIfChanged('siteState', only.state);
      }
    }
    city.markAsTouched();
    city.updateValueAndValidity();
  }

  openContacts(): void {
    const record = this.record();
    if (!record) return;
    this.dialogs.open<void, SiteContactsDialogData>(SiteContactsDialogComponent, {
      data: { siteId: record.siteId, siteName: record.siteName, permission: this.mode !== 'view' && !this.locked() ? 'Update' : 'View' },
      size: 'xl',
      ariaLabel: 'Site Contacts',
    });
  }

  /** Legacy btnComment_Click: the comment of a locked site is read-only (GetFormMode is V). */
  openComments(): void {
    const record = this.record();
    if (!record) return;
    const permission = this.mode !== 'view' && !this.locked() ? 'Update' : 'View';
    this.dialogs.open<void, SiteCommentsDialogData>(SiteCommentsDialogComponent, {
      data: { siteId: record.siteId, siteName: record.siteName, permission },
      size: 'lg',
      ariaLabel: 'Site Comments',
      disableClose: permission === 'Update',
    });
  }

  /** Legacy btnSiteHistory_Click. */
  openHistory(): void {
    const record = this.record();
    if (!record) return;
    this.dialogs.open<void, SiteHistoryDialogData>(SiteHistoryDialogComponent, {
      data: { siteId: record.siteId, siteName: record.siteName },
      size: 'xl',
      ariaLabel: 'Site History',
    });
  }

  requestClose(): void {
    if (this.readOnly() || !this.form.dirty) {
      this.dialogRef.close();
      return;
    }
    this.confirmations
      .confirm({ title: 'Discard changes?', message: DISCARD_CHANGES_MESSAGE, confirmLabel: 'Discard', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.dialogRef.close());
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
    this.saving.set(true);
    this.conflict.set(false);
    const request: Observable<SiteDto> =
      this.mode === 'create' || !record ? this.api.create(payload) : this.api.update(record.siteId, { ...payload, rowVersion: record.rowVersion });
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success('Site record saved.');
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /**
   * The request body: text trimmed and upper case, blanks and "NONE" as null, the zip without separators; without a
   * client there is no client banner, location code or incident e-mails (usp_site removes the site_client row).
   */
  buildPayload(): SiteSaveRequest {
    const v = this.form.getRawValue();
    const upper = (value: string): string => value.toUpperCase().trim();
    const client = v.clientUid !== NONE ? trimmedOrNull(v.clientUid) : null;
    return {
      siteName: upper(v.siteName),
      siteAddr1: upper(v.siteAddr1),
      siteAddr2: trimmedOrNull(upper(v.siteAddr2)),
      siteCity: trimmedOrNull(upper(v.siteCity)),
      siteState: trimmedOrNull(upper(v.siteState)),
      siteZip: cleanZip(v.siteZip),
      siteCountry: v.siteCountry,
      sitePhoneNum: trimmedOrNull(v.sitePhoneNum),
      storeNum: trimmedOrNull(upper(v.storeNum)),
      custSiteCd: trimmedOrNull(upper(v.custSiteCd)),
      nickname: trimmedOrNull(upper(v.nickname)),
      statusCd: v.statusCd,
      siteTypeCd: v.siteTypeCd,
      siteBusinessId: client && v.siteBusinessId !== NONE ? Number(v.siteBusinessId) : null,
      clientUid: client,
      caLocationCd: client ? trimmedOrNull(upper(v.caLocationCd)) : null,
      incidentEmails: client ? normalizeIncidentEmails(v.incidentEmails) : null,
      activeInd: (v.activeInd === 'N' ? 'N' : 'Y') as Flag,
      siteLockedInd: (v.siteLockedInd === 'Y' ? 'Y' : 'N') as Flag,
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
      this.toasts.warning('This site no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'Site save failed. Try again.') + reference);
  }

  private setIfChanged(name: 'siteZip' | 'siteCity' | 'siteState' | 'statusCd' | 'siteTypeCd', value: string): void {
    const control = this.form.controls[name];
    if (control.value === value) return;
    control.setValue(value);
    control.markAsDirty();
  }

  private zipKey(): string {
    return `${this.form.controls.siteCountry.value.trim().toUpperCase()}|${cleanZip(this.form.controls.siteZip.value)}`;
  }

  private zipValidator(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
      const message = zipShapeError(String(control.value ?? ''), this.country());
      return message ? { zip: message } : null;
    };
  }

  private phoneValidator(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null =>
      matchesMask(String(control.value ?? ''), phoneMaskOf(this.country())) ? null : { phoneMask: true };
  }

  /** Legacy CheckZipCode: a zip with several cities needs one of them ("--SELECT CITY--" is refused). */
  private cityValidator(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
      const cities = this.cities();
      return cities.length > 1 && !cityFor(cities, String(control.value ?? '')) ? { cityInZip: true } : null;
    };
  }
}
