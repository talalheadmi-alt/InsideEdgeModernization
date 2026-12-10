import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Observable, catchError, filter, finalize, forkJoin, map, of, switchMap } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { DateInputComponent } from '../../../../shared/components/form/date-input/date-input.component';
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
import { toIsoDate } from '../../../../shared/utils/format';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { formatToMask, matchesMask, removeMaskLiterals } from '../../../../shared/utils/input-mask';
import { legacyEmailListValidator } from '../../../../shared/utils/legacy-email';
import { NONE, countryOf, defaultCountry, formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { EmployeeCreditCardsDialogComponent } from './employee-credit-cards-dialog.component';
import {
  DATE_RANGE_MESSAGE,
  EMAIL_LIST_MESSAGE,
  LAN_ID_MESSAGE,
  MAX_DATE,
  MIN_DATE,
  NO_GPS_SOURCE,
  REASON_COMMENTS_MESSAGE,
  TERM_BEFORE_HIRE_MESSAGE,
  VEHICLE_GPS_SOURCE,
  changesNeedingReason,
  cleanPayrollId,
  dateRangeValidator,
  employeeLabel,
  employmentTypeChoices,
  lanIdValidator,
  noAngleBracketsValidator,
  same,
  todayValue,
} from '../rules/employee-form.rules';
import { EmployeeHistoryDialogComponent } from './employee-history-dialog.component';
import { EmployeePhoneNumbersDialogComponent } from './employee-phone-numbers-dialog.component';
import { EmployeeSameNameDialogComponent, EmployeeSameNameDialogData, EmployeeSameNameDialogResult } from './employee-same-name-dialog.component';
import { EmployeeSkillCodesDialogComponent } from './employee-skill-codes-dialog.component';
import { EmployeesApiService } from '../services/employees-api.service';
import {
  EmployeeCodeOption,
  EmployeeCountryLookup,
  EmployeeCreated,
  EmployeeDispatchZoneOption,
  EmployeeDto,
  EmployeeOptions,
  EmployeeReasonOption,
  EmployeeRegionOption,
  EmployeeSaveRequest,
  EmployeeStateLookup,
  EmployeeTabDialogData,
  EmployeeTypeLookup,
  EmploymentTypeLookup,
  Flag,
  SAME_NAME_CODE,
} from '../models/employees.models';

export type EmployeeDialogMode = 'create' | 'edit' | 'view';

export interface EmployeeFormDialogData {
  mode: EmployeeDialogMode;
  employeeId?: number;
  /** Update on the "Employee" menu. */
  canUpdate: boolean;
}

/** "created" and "open" ask the list to open that employee (legacy: the saved or the existing employee is loaded). */
export type EmployeeFormDialogResult =
  | { kind: 'saved'; employee: EmployeeDto }
  | { kind: 'created'; employeeId: number }
  | { kind: 'open'; employeeId: number }
  | { kind: 'missing' };

export type EmployeeTab = 'phones' | 'skills' | 'cards' | 'history';

export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
/** Legacy 20001 (CONCURRENCY). */
const CONFLICT_MESSAGE = 'This employee was changed by another user after you opened it. Reload it to see the changes, then save again.';
const NO_OPTIONS: EmployeeOptions = { addressPermission: 'None' };
const EMAIL_SEPARATOR = ',';
/** emp_zip is varchar(9): the zip without the separators of the mask. */
const ZIP_MAX_LENGTH = 9;

type Option = { value: string; label: string };

type ControlName =
  | 'lastName'
  | 'firstName'
  | 'employeeTypeCode'
  | 'employmentTypeCode'
  | 'hireDate'
  | 'termDate'
  | 'titleCode'
  | 'departmentId'
  | 'reportsTo'
  | 'officeCode'
  | 'region'
  | 'dispatchZone'
  | 'company'
  | 'address1'
  | 'address2'
  | 'country'
  | 'state'
  | 'city'
  | 'zip'
  | 'email'
  | 'payrollEmail'
  | 'lanId'
  | 'payrollId'
  | 'comments'
  | 'gpsSourceCode'
  | 'reasonCode'
  | 'reasonComments';

type SelectName =
  | 'employeeTypeCode'
  | 'employmentTypeCode'
  | 'titleCode'
  | 'departmentId'
  | 'officeCode'
  | 'region'
  | 'dispatchZone'
  | 'state'
  | 'gpsSourceCode'
  | 'reasonCode';

type UpperName = 'lastName' | 'firstName' | 'company' | 'address1' | 'address2' | 'city' | 'lanId';

/** The values the dependent rules of the form read (employment type list, required zones, reason code). */
interface DependentValues {
  employeeTypeCode: string;
  employmentTypeCode: string;
  consultantIndicator: string;
  activeIndicator: string;
  hireDate: string | null;
  termDate: string | null;
  reasonCode: string;
}

function trimmedOrNull(value: string | null | undefined): string | null {
  const text = (value ?? '').trim();
  return text ? text : null;
}

function flagOf(value: string | null | undefined, fallback: Flag): Flag {
  const text = (value ?? '').trim().toUpperCase();
  return text === 'Y' || text === 'N' ? text : fallback;
}

function codeOrNone(value: string | null | undefined): string {
  const text = (value ?? '').trim();
  return text ? text : NONE;
}

function noneToNull(value: string): string | null {
  return value === NONE ? null : trimmedOrNull(value);
}

function numberOrNull(value: string): number | null {
  return value === NONE || value.trim() === '' ? null : Number(value);
}

/**
 * Add, change or view one employee (legacy Employee\EmployeeProfile.cs). Fields, captions and rules of the legacy
 * form: Last Name, First Name, Employee Type, Employment Type, Office and Country are required, Hire Date too for a
 * new employee (today by default); the text boxes are upper case; the employment types follow the employee type and
 * Consultant?; Region and Dispatch Zone are required when the employee type says so; Active? unchecked sets the Term
 * Date to today; a change of the employee type, dates, consultant, active or employment type needs a Reason Code. The
 * address follows the field-level permission "empAddressControl". A saved employee opens its tabs and View History.
 */
@Component({
  selector: 'app-employee-form-dialog',
  imports: [
    AlertComponent,
    ButtonComponent,
    DateInputComponent,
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
  templateUrl: './employee-form-dialog.component.html',
})
export class EmployeeFormDialogComponent implements OnInit {
  private readonly api = inject(EmployeesApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogs = inject(DialogService);
  private readonly dialogRef = inject<DialogRef<EmployeeFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<EmployeeFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view' || !this.data.canUpdate;
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly minDate = MIN_DATE;
  readonly maxDate = MAX_DATE;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly busy = signal(false);
  readonly record = signal<EmployeeDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly employeeTypes = signal<EmployeeTypeLookup[]>([]);
  readonly employmentTypes = signal<EmploymentTypeLookup[]>([]);
  readonly titles = signal<EmployeeCodeOption[]>([]);
  readonly departments = signal<EmployeeCodeOption[]>([]);
  readonly offices = signal<EmployeeCodeOption[]>([]);
  readonly regions = signal<EmployeeRegionOption[]>([]);
  readonly dispatchZones = signal<EmployeeDispatchZoneOption[]>([]);
  readonly gpsSources = signal<EmployeeCodeOption[]>([]);
  readonly reasonCodes = signal<EmployeeReasonOption[]>([]);
  readonly countries = signal<EmployeeCountryLookup[]>([]);
  readonly states = signal<EmployeeStateLookup[]>([]);
  readonly options = signal<EmployeeOptions>(NO_OPTIONS);
  private readonly country = signal<EmployeeCountryLookup | undefined>(undefined);
  private readonly values = signal<DependentValues | null>(null);

  readonly selectedType = computed(() => this.employeeTypes().find((type) => same(type.code, this.values()?.employeeTypeCode)));
  readonly regionRequired = computed(() => same(this.selectedType()?.zoneRequiredIndicator, 'Y'));
  readonly dispatchZoneRequired = computed(() => same(this.selectedType()?.dispatchZoneRequiredIndicator, 'Y'));
  /** Legacy drpConsultantType: the types of the employee type and Consultant? setting; a stored type is kept while they do not change. */
  readonly employmentOptions = computed<Option[]>(() => {
    const values = this.values();
    if (!values) return [];
    const list = employmentTypeChoices(this.employmentTypes(), values.employeeTypeCode, values.consultantIndicator).map((type) => ({
      value: type.code.trim(),
      label: type.description,
    }));
    const record = this.record();
    const stored = record?.employmentTypeCode?.trim();
    if (
      record &&
      stored &&
      same(values.employeeTypeCode, record.employeeTypeCode) &&
      same(values.consultantIndicator, record.consultantIndicator) &&
      !list.some((option) => same(option.value, stored))
    ) {
      list.push({ value: stored, label: record.employmentTypeDescription?.trim() || stored });
    }
    return list;
  });
  /** Legacy drpConsultantType_SelectedIndexChanged: Payroll Email shows for employment types with payroll_email_ind Y. */
  readonly payrollEmailShown = computed(() => {
    const type = this.employmentTypes().find((item) => same(item.code, this.values()?.employmentTypeCode));
    return !!type && same(type.payrollEmailIndicator, 'Y');
  });
  readonly trackedChanges = computed<string[]>(() => {
    const record = this.record();
    const values = this.values();
    return this.mode === 'edit' && !this.readOnly && record && values ? changesNeedingReason(record, values) : [];
  });
  readonly selectedReason = computed(() => this.reasonCodes().find((reason) => same(reason.code, this.values()?.reasonCode)));
  readonly reasonCommentsRequired = computed(() => this.trackedChanges().length > 0 && same(this.selectedReason()?.commentsRequiredIndicator, 'Y'));
  readonly addressEditable = computed(() => !this.readOnly && (this.mode === 'create' || this.options().addressPermission === 'Update'));
  readonly zipMask = computed(() => this.country()?.zipMask?.trim() || '');

  readonly form = new FormGroup({
    employeeId: new FormControl({ value: '', disabled: true }, { nonNullable: true }),
    lastName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(30), noAngleBracketsValidator()] }),
    firstName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(30), noAngleBracketsValidator()] }),
    employeeTypeCode: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    employmentTypeCode: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    consultantIndicator: new FormControl<string>('N', { nonNullable: true }),
    activeIndicator: new FormControl<string>('Y', { nonNullable: true }),
    hireDate: new FormControl<string | null>(null, { validators: [(control: AbstractControl) => this.hireDateRequired(control), dateRangeValidator()] }),
    termDate: new FormControl<string | null>({ value: null, disabled: true }, { validators: [dateRangeValidator(), (control: AbstractControl) => this.termAfterHire(control)] }),
    titleCode: new FormControl(NONE, { nonNullable: true }),
    departmentId: new FormControl(NONE, { nonNullable: true }),
    reportsTo: new FormControl<number | null>(null),
    officeCode: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    region: new FormControl(NONE, { nonNullable: true, validators: [(control: AbstractControl) => this.requiredWhen(control, this.regionRequired())] }),
    dispatchZone: new FormControl(NONE, { nonNullable: true, validators: [(control: AbstractControl) => this.requiredWhen(control, this.dispatchZoneRequired())] }),
    company: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(35), noAngleBracketsValidator()] }),
    address1: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100), noAngleBracketsValidator()] }),
    address2: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100), noAngleBracketsValidator()] }),
    country: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    state: new FormControl(NONE, { nonNullable: true }),
    city: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(35)] }),
    zip: new FormControl('', { nonNullable: true, validators: [(control: AbstractControl) => this.zipCheck(control)] }),
    email: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(50), legacyEmailListValidator(EMAIL_SEPARATOR)] }),
    payrollEmail: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(50), (control: AbstractControl) => this.payrollEmailCheck(control)] }),
    lanId: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(50), lanIdValidator()] }),
    payrollId: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(35)] }),
    comments: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(255)] }),
    gpsSourceCode: new FormControl(NO_GPS_SOURCE, { nonNullable: true }),
    shipToHoldIndicator: new FormControl<string>('N', { nonNullable: true }),
    reasonCode: new FormControl({ value: '', disabled: true }, { nonNullable: true, validators: [Validators.required] }),
    reasonComments: new FormControl(
      { value: '', disabled: true },
      { nonNullable: true, validators: [Validators.maxLength(255), (control: AbstractControl) => this.reasonCommentsCheck(control)] },
    ),
  });

  readonly title = computed(() => {
    if (this.mode === 'create') return 'New Employee';
    const record = this.record();
    return `${this.mode === 'edit' && !this.readOnly ? 'Edit' : 'View'} Employee${record ? ` ${employeeLabel(record)}` : ''}`;
  });
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDate));
  readonly assignedTruck = computed(() => {
    const truck = this.record()?.assignedTruckNumber;
    return truck ? String(truck) : '';
  });
  readonly hasTruck = computed(() => !!this.record()?.truckId);
  readonly truckActive = computed(() => this.hasTruck() && same(this.record()?.truckActiveIndicator, 'Y'));
  readonly truckGpsEnabled = computed(() => this.hasTruck() && this.record()?.truckGpsEnabled === true);
  readonly arsValid = computed(() => same(this.record()?.arsValidIndicator, 'Y'));
  readonly typeOptions = computed<Option[]>(() =>
    this.withCurrent(
      this.employeeTypes().map((type) => ({ code: type.code, description: type.description })),
      this.record()?.employeeTypeCode,
      this.record()?.employeeTypeDescription,
    ),
  );
  readonly titleOptions = computed<Option[]>(() => [
    { value: NONE, label: 'NONE' },
    ...this.withCurrent(this.titles(), this.record()?.titleCode, this.record()?.titleDescription),
  ]);
  readonly departmentOptions = computed<Option[]>(() => [
    { value: NONE, label: 'NONE' },
    ...this.withCurrent(this.departments(), this.record()?.departmentId, this.record()?.departmentDescription),
  ]);
  readonly officeOptions = computed<Option[]>(() => this.withCurrent(this.offices(), this.record()?.officeCode, this.record()?.officeDescription));
  readonly regionOptions = computed<Option[]>(() => {
    const list = this.regions().map((region) => ({ value: String(region.region), label: region.description }));
    const stored = this.record()?.region;
    if (stored !== null && stored !== undefined && !list.some((option) => option.value === String(stored))) {
      list.push({ value: String(stored), label: String(stored) });
    }
    return [{ value: NONE, label: 'NONE' }, ...list];
  });
  readonly dispatchZoneOptions = computed<Option[]>(() => {
    const list = this.dispatchZones().map((zone) => ({ value: String(zone.dispatchZone), label: zone.description }));
    const stored = this.record()?.dispatchZone;
    if (stored !== null && stored !== undefined && !list.some((option) => option.value === String(stored))) {
      list.push({ value: String(stored), label: String(stored) });
    }
    return [{ value: NONE, label: 'NONE' }, ...list];
  });
  /** Legacy FillGpsSourceCombo: Vehicle only for an employee with an assigned truck; a stored inactive source stays visible. */
  readonly gpsOptions = computed<Option[]>(() => {
    const record = this.record();
    const withTruck = !!record?.assignedTruckNumber;
    const sources = this.gpsSources().filter((source) => withTruck || !same(source.code, VEHICLE_GPS_SOURCE));
    return this.withCurrent(sources, record?.gpsSourceCode, record?.gpsSourceDescription);
  });
  readonly reasonOptions = computed<Option[]>(() =>
    this.reasonCodes().map((reason) => ({ value: reason.code.trim(), label: `${reason.code.trim()} - ${reason.description}` })),
  );
  readonly countryOptions = computed<Option[]>(() => this.countries().map((c) => ({ value: c.countryCode, label: `${c.countryCode} - ${c.countryName}` })));
  readonly stateOptions = computed<Option[]>(() => {
    const list = this.states().map((s) => ({ value: s.stateCode, label: `${s.stateCode} - ${s.stateName}` }));
    const stored = this.record()?.state?.trim();
    if (stored && !list.some((option) => same(option.value, stored)) && same(this.form.controls.country.value, this.record()?.country)) {
      list.push({ value: stored, label: stored });
    }
    return [{ value: NONE, label: 'NONE' }, ...list];
  });

  /** Legacy Reports To list: active employees by id or by "Last" / "Last, First". */
  readonly reportsToSource: LookupSource = {
    search: (term: string) =>
      this.api.reportsTo(term).pipe(map((rows) => rows.map((row): LookupOption => ({ value: row.employeeId, label: row.name })))),
    resolve: (value: string | number) => {
      const record = this.record();
      if (record && record.reportsTo === Number(value) && record.reportsToName) {
        return of<LookupOption | null>({ value: record.reportsTo, label: record.reportsToName });
      }
      return this.api.reportsTo(String(value)).pipe(
        map((rows) => {
          const row = rows.find((item) => item.employeeId === Number(value));
          return row ? { value: row.employeeId, label: row.name } : null;
        }),
      );
    },
  };

  constructor() {
    const controls = this.form.controls;
    // Legacy chkActive_CheckedChanged: active clears the Term Date and locks it; inactive sets it to today.
    controls.activeIndicator.valueChanges.pipe(takeUntilDestroyed()).subscribe((active) => {
      if (this.readOnly) return;
      if (active === 'N') {
        controls.termDate.enable({ emitEvent: false });
        controls.termDate.setValue(todayValue(), { emitEvent: false });
        controls.termDate.markAsDirty();
      } else {
        controls.termDate.setValue(null, { emitEvent: false });
        controls.termDate.disable({ emitEvent: false });
      }
    });
    // Legacy chkConsultant_Click: the employment types are filtered again.
    controls.consultantIndicator.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.refitEmploymentType());
    controls.hireDate.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => controls.termDate.updateValueAndValidity({ emitEvent: false }));
    this.form.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.onFormChanged());
  }

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const record$: Observable<EmployeeDto | null> = this.mode !== 'create' && this.data.employeeId !== undefined ? this.api.get(this.data.employeeId) : of(null);
    forkJoin({
      employeeTypes: this.api.employeeTypes(),
      employmentTypes: this.api.employmentTypes(),
      titles: this.api.titles(),
      departments: this.api.departments(),
      offices: this.api.offices(),
      regions: this.api.regions(),
      dispatchZones: this.api.dispatchZones(),
      gpsSources: this.api.gpsSources(),
      reasonCodes: this.mode === 'edit' && !this.readOnly ? this.api.reasonCodes() : of<EmployeeReasonOption[]>([]),
      countries: this.api.countries(),
      options: this.mode === 'create' ? of(NO_OPTIONS) : this.api.options().pipe(catchError(() => of(NO_OPTIONS))),
      record: record$,
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.employeeTypes.set(result.employeeTypes);
          this.employmentTypes.set(result.employmentTypes);
          this.titles.set(result.titles);
          this.departments.set(result.departments);
          this.offices.set(result.offices);
          this.regions.set(result.regions);
          this.dispatchZones.set(result.dispatchZones);
          this.gpsSources.set(result.gpsSources);
          this.reasonCodes.set(result.reasonCodes);
          this.countries.set(result.countries);
          this.options.set(result.options);
          this.initialize(result.record);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This employee no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The employee could not be loaded. Try again.'));
          }
        },
      });
  }

  private initialize(record: EmployeeDto | null): void {
    this.record.set(record);
    this.form.reset(undefined, { emitEvent: false });
    // Legacy clearAddress / AddEmployee: a new employee starts in the US, active, not a consultant, hired today, GPS None.
    const countryCode = record ? (record.country ?? '').trim() : defaultCountry(this.countries());
    const country = countryOf(this.countries(), countryCode);
    this.country.set(country);
    if (record) {
      this.form.patchValue(
        {
          employeeId: String(record.employeeId),
          lastName: record.lastName ?? '',
          firstName: record.firstName ?? '',
          employeeTypeCode: record.employeeTypeCode?.trim() ?? '',
          employmentTypeCode: record.employmentTypeCode?.trim() ?? '',
          consultantIndicator: flagOf(record.consultantIndicator, 'N'),
          activeIndicator: flagOf(record.activeIndicator, 'Y'),
          hireDate: record.hireDate ?? null,
          termDate: record.termDate ?? null,
          titleCode: codeOrNone(record.titleCode),
          departmentId: codeOrNone(record.departmentId),
          reportsTo: record.reportsTo ? record.reportsTo : null,
          officeCode: record.officeCode?.trim() ?? '',
          region: record.region === null || record.region === undefined ? NONE : String(record.region),
          dispatchZone: record.dispatchZone === null || record.dispatchZone === undefined ? NONE : String(record.dispatchZone),
          company: record.company ?? '',
          address1: record.address1 ?? '',
          address2: record.address2 ?? '',
          country: countryCode,
          state: codeOrNone(record.state),
          city: record.city ?? '',
          zip: formatToMask(record.zip?.trim(), country?.zipMask),
          email: record.email ?? '',
          payrollEmail: record.payrollEmail ?? '',
          lanId: record.lanId ?? '',
          // Legacy GetEmployeeDetails: a payroll id of 0 shows blank.
          payrollId: record.payrollId === '0' ? '' : (record.payrollId ?? ''),
          comments: record.comments ?? '',
          gpsSourceCode: record.gpsSourceCode?.trim() || NO_GPS_SOURCE,
          shipToHoldIndicator: flagOf(record.shipToHoldIndicator, 'N'),
        },
        { emitEvent: false },
      );
    } else {
      this.form.patchValue(
        {
          country: countryCode,
          state: NONE,
          activeIndicator: 'Y',
          consultantIndicator: 'N',
          hireDate: todayValue(),
          gpsSourceCode: NO_GPS_SOURCE,
          shipToHoldIndicator: 'N',
        },
        { emitEvent: false },
      );
    }
    if (countryCode) this.loadStates(countryCode);
    this.applyEnabledState();
    this.onFormChanged();
    this.form.markAsPristine();
    this.form.markAsUntouched();
  }

  /** Which controls can change: all read-only without Update; Ship to Hold? only for a new employee; the address by permission. */
  private applyEnabledState(): void {
    if (this.readOnly) {
      this.form.disable({ emitEvent: false });
      return;
    }
    const controls = this.form.controls;
    const toggle = (control: AbstractControl, enabled: boolean): void => {
      if (enabled) control.enable({ emitEvent: false });
      else control.disable({ emitEvent: false });
    };
    // Legacy: the Term Date is locked for an active employee and for a new one until Active? is unchecked.
    toggle(controls.termDate, controls.activeIndicator.value === 'N');
    toggle(controls.shipToHoldIndicator, this.mode === 'create');
    const address = this.addressEditable();
    for (const control of [controls.country, controls.state, controls.city, controls.zip]) toggle(control, address);
  }

  private loadStates(code: string): void {
    this.states.set([]);
    this.api
      .states(code)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (states) => {
          if (this.form.controls.country.value === code) this.states.set(states);
        },
        error: () => undefined,
      });
  }

  /** Keeps the dependent rules in step with the form: the reason code, the required zones and the payroll e-mail. */
  private onFormChanged(): void {
    const raw = this.form.getRawValue();
    this.values.set({
      employeeTypeCode: raw.employeeTypeCode,
      employmentTypeCode: raw.employmentTypeCode,
      consultantIndicator: raw.consultantIndicator,
      activeIndicator: raw.activeIndicator,
      hireDate: raw.hireDate,
      termDate: raw.termDate,
      reasonCode: raw.reasonCode,
    });
    if (this.readOnly) return;
    const controls = this.form.controls;
    // Legacy EnableReasonCode: the Reason Code is open (and required) only while a tracked field differs from the saved one.
    if (this.trackedChanges().length) {
      controls.reasonCode.enable({ emitEvent: false });
      controls.reasonComments.enable({ emitEvent: false });
    } else if (controls.reasonCode.enabled || controls.reasonCode.value || controls.reasonComments.value) {
      controls.reasonCode.setValue('', { emitEvent: false });
      controls.reasonComments.setValue('', { emitEvent: false });
      controls.reasonCode.disable({ emitEvent: false });
      controls.reasonComments.disable({ emitEvent: false });
    }
    for (const control of [controls.region, controls.dispatchZone, controls.payrollEmail, controls.reasonComments]) {
      control.updateValueAndValidity({ emitEvent: false });
    }
  }

  /** Clears the employment type when it no longer fits the employee type and Consultant? (legacy re-bound list). */
  private refitEmploymentType(): void {
    if (this.readOnly) return;
    this.onFormChanged();
    const employment = this.form.controls.employmentTypeCode;
    if (employment.value && !this.employmentOptions().some((option) => same(option.value, employment.value))) {
      employment.setValue('', { emitEvent: false });
      employment.markAsTouched();
      this.onFormChanged();
    }
  }

  errorOf(name: ControlName, label: string): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) {
      if (name === 'reasonCode') return `Select a Reason Code: ${this.trackedChanges().join(', ')} changed.`;
      return `${label} is required.`;
    }
    if (errors['maxlength']) return `${label} can have at most ${(errors['maxlength'] as { requiredLength: number }).requiredLength} characters.`;
    if (errors['angleBrackets']) return 'Do not use the characters < or >.';
    if (errors['lanId']) return LAN_ID_MESSAGE;
    if (errors['email']) return EMAIL_LIST_MESSAGE;
    if (errors['zipLength']) return `Use at most ${ZIP_MAX_LENGTH} characters.`;
    if (errors['zipMask']) return `Enter a valid zip code. The format for this country is ${this.zipMask()}.`;
    if (errors['dateRange']) return DATE_RANGE_MESSAGE;
    if (errors['termBeforeHire']) return TERM_BEFORE_HIRE_MESSAGE;
    if (errors['reasonComments']) return REASON_COMMENTS_MESSAGE;
    return null;
  }

  isDisabled(name: SelectName | 'country'): boolean {
    return this.form.controls[name].disabled;
  }

  /** The legacy text boxes are CharacterCasing.Upper. */
  toUpper(event: Event, name: UpperName): void {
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

  /** Legacy txtPaycor_TextChanged: special characters are removed as they are typed. */
  onPayrollIdInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const value = cleanPayrollId(input.value);
    if (value !== input.value) input.value = value;
    this.form.controls.payrollId.setValue(value);
  }

  setSelect(name: SelectName, value: string): void {
    const control = this.form.controls[name];
    if (control.value === value || control.disabled) return;
    control.setValue(value, { emitEvent: false });
    control.markAsDirty();
    control.markAsTouched();
    if (name === 'employeeTypeCode') {
      // Legacy cmbEmpType_SelectedIndexChanged: GPS Source back to None and the employment types filtered again.
      if (this.form.controls.gpsSourceCode.enabled) this.form.controls.gpsSourceCode.setValue(NO_GPS_SOURCE, { emitEvent: false });
      this.refitEmploymentType();
    }
    this.onFormChanged();
  }

  /** Changing the country changes the zip mask and the state list (legacy address control). */
  setCountry(code: string): void {
    const control = this.form.controls.country;
    if (control.value === code || control.disabled) return;
    control.setValue(code, { emitEvent: false });
    control.markAsDirty();
    control.markAsTouched();
    this.country.set(countryOf(this.countries(), code));
    this.form.controls.state.setValue(NONE, { emitEvent: false });
    this.loadStates(code);
    this.form.controls.zip.updateValueAndValidity({ emitEvent: false });
    this.onFormChanged();
  }

  openTab(tab: EmployeeTab): void {
    const record = this.record();
    if (!record) return;
    const data: EmployeeTabDialogData = { employeeId: record.employeeId, name: employeeLabel(record), canUpdate: !this.readOnly };
    switch (tab) {
      case 'phones':
        this.dialogs.open<void, EmployeeTabDialogData>(EmployeePhoneNumbersDialogComponent, { data, size: 'xl', ariaLabel: 'Phone Numbers' });
        break;
      case 'skills':
        this.dialogs.open<void, EmployeeTabDialogData>(EmployeeSkillCodesDialogComponent, { data, size: 'lg', ariaLabel: 'Skill Codes' });
        break;
      case 'cards':
        this.dialogs.open<void, EmployeeTabDialogData>(EmployeeCreditCardsDialogComponent, { data, size: 'lg', ariaLabel: 'Credit Cards' });
        break;
      case 'history':
        this.dialogs.open<void, EmployeeTabDialogData>(EmployeeHistoryDialogComponent, { data, size: 'xl', ariaLabel: 'View Employee History' });
        break;
    }
  }

  /** A temporary password by e-mail (the portal's forgot-password path). */
  resetPassword(): void {
    const record = this.record();
    if (!record || this.readOnly || this.busy()) return;
    this.confirmations
      .confirm({
        title: 'Reset password?',
        message: `Email a new temporary password to ${employeeLabel(record)}? The current temporary password stops working.`,
        confirmLabel: 'Reset Password',
      })
      .pipe(
        filter(Boolean),
        switchMap(() => {
          this.busy.set(true);
          return this.api.resetPassword(record.employeeId).pipe(finalize(() => this.busy.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => this.toasts.success(`A temporary password was emailed to ${result.emailAddress}.`),
        error: (error: unknown) => this.toasts.error(problemMessage(toApiProblem(error), 'The password could not be reset. Try again.')),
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

  /** Saves; allowSameName is true once the user confirmed that a second employee with the same name is a different person. */
  save(allowSameName = false): void {
    if (this.saving() || this.readOnly || this.loading()) return;
    this.onFormChanged();
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      this.formError.set('Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    this.conflict.set(false);
    const payload = this.buildPayload();
    const record = this.record();
    const raw = this.form.getRawValue();
    this.saving.set(true);
    if (this.mode === 'create' || !record) {
      this.api
        .create({ ...payload, shipToHoldIndicator: flagOf(raw.shipToHoldIndicator, 'N'), allowSameName })
        .pipe(
          finalize(() => this.saving.set(false)),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe({
          next: (created) => this.afterCreate(created),
          error: (error: unknown) => this.handleSaveError(error),
        });
      return;
    }
    const tracked = this.trackedChanges().length > 0;
    this.api
      .update(record.employeeId, {
        ...payload,
        reasonCode: tracked ? trimmedOrNull(raw.reasonCode) : null,
        reasonComments: tracked ? trimmedOrNull(raw.reasonComments) : null,
        rowVersion: record.rowVersion,
      })
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          // Legacy 818 (EMPLOYEE_SAVED).
          this.toasts.success('Employee record saved.');
          this.dialogRef.close({ kind: 'saved', employee: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /** The request body: text trimmed, the legacy upper-case boxes upper-cased, "NONE" and blanks as null, the zip without separators. */
  buildPayload(): EmployeeSaveRequest {
    const v = this.form.getRawValue();
    const upper = (value: string): string => value.trim().toUpperCase();
    return {
      lastName: upper(v.lastName),
      firstName: upper(v.firstName),
      employeeTypeCode: v.employeeTypeCode.trim(),
      employmentTypeCode: v.employmentTypeCode.trim(),
      titleCode: noneToNull(v.titleCode),
      departmentId: noneToNull(v.departmentId),
      reportsTo: v.reportsTo ? Number(v.reportsTo) : null,
      officeCode: v.officeCode.trim(),
      region: numberOrNull(v.region),
      dispatchZone: numberOrNull(v.dispatchZone),
      company: trimmedOrNull(upper(v.company)),
      address1: trimmedOrNull(upper(v.address1)),
      address2: trimmedOrNull(upper(v.address2)),
      city: trimmedOrNull(upper(v.city)),
      state: noneToNull(v.state),
      zip: trimmedOrNull(upper(removeMaskLiterals(v.zip, this.zipMask()))),
      country: v.country.trim(),
      email: trimmedOrNull(v.email),
      payrollEmail: trimmedOrNull(v.payrollEmail),
      lanId: trimmedOrNull(upper(v.lanId)),
      payrollId: trimmedOrNull(cleanPayrollId(v.payrollId)),
      hireDate: v.hireDate || null,
      termDate: v.termDate || null,
      activeIndicator: flagOf(v.activeIndicator, 'Y'),
      consultantIndicator: flagOf(v.consultantIndicator, 'N'),
      comments: trimmedOrNull(v.comments),
      gpsSourceCode: v.gpsSourceCode.trim() || NO_GPS_SOURCE,
    };
  }

  /** Legacy SaveEmployee for a new employee: the new warehouse is reported, a temporary password is mailed, the employee is opened. */
  private afterCreate(created: EmployeeCreated): void {
    const employeeId = created.employee.employeeId;
    const warehouse = created.warehouseId ? ` Warehouse ${created.warehouseId} was created for this employee.` : '';
    this.toasts.success(`Employee ${employeeId} was saved.${warehouse}`);
    if (created.passwordEmailedTo) this.toasts.info(`A temporary password was emailed to ${created.passwordEmailedTo}.`);
    if (created.passwordNotice) this.toasts.warning(created.passwordNotice);
    this.dialogRef.close({ kind: 'created', employeeId });
  }

  private handleSaveError(error: unknown): void {
    // The same-name popup can answer at once, before finalize runs.
    this.saving.set(false);
    const problem = toApiProblem(error);
    if (problem.code === SAME_NAME_CODE) {
      this.askSameName(problem.detail ?? null);
      return;
    }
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
      this.toasts.warning('This employee no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'The employee could not be saved. Try again.') + reference);
  }

  /** Legacy 10006: an employee with the same first and last name exists; open one of them or save this one anyway. */
  private askSameName(message: string | null): void {
    const raw = this.form.getRawValue();
    this.dialogs
      .open<EmployeeSameNameDialogResult, EmployeeSameNameDialogData>(EmployeeSameNameDialogComponent, {
        data: { lastName: raw.lastName.trim().toUpperCase(), firstName: raw.firstName.trim().toUpperCase(), message },
        size: 'xl',
        ariaLabel: 'Employee with the same name',
        disableClose: true,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((answer) => {
        if (!answer) return;
        if (answer.action === 'save') this.save(true);
        else this.dialogRef.close({ kind: 'open', employeeId: answer.employeeId });
      });
  }

  /** The active options plus the stored code when it is no longer active (the legacy form shows the stored text). */
  private withCurrent(options: EmployeeCodeOption[], code: string | null | undefined, description: string | null | undefined): Option[] {
    const list = options.map((option) => ({ value: option.code.trim(), label: option.description }));
    const current = (code ?? '').trim();
    if (current && !list.some((option) => same(option.value, current))) list.push({ value: current, label: description?.trim() || current });
    return list;
  }

  private hireDateRequired(control: AbstractControl): ValidationErrors | null {
    // Legacy AddEmployee: "while adding new employee hire date is mandatory".
    return this.data.mode === 'create' && !control.value ? { required: true } : null;
  }

  private termAfterHire(control: AbstractControl): ValidationErrors | null {
    const term = toIsoDate(control.value as string | null);
    const hire = toIsoDate((this.form?.controls.hireDate.value as string | null | undefined) ?? null);
    return term && hire && term < hire ? { termBeforeHire: true } : null;
  }

  private requiredWhen(control: AbstractControl, required: boolean): ValidationErrors | null {
    const value = String(control.value ?? '');
    return required && (!value || value === NONE) ? { required: true } : null;
  }

  private zipCheck(control: AbstractControl): ValidationErrors | null {
    const value = String(control.value ?? '');
    const mask = this.country()?.zipMask;
    if (removeMaskLiterals(value, mask).trim().length > ZIP_MAX_LENGTH) return { zipLength: true };
    return matchesMask(value, mask) ? null : { zipMask: true };
  }

  private payrollEmailCheck(control: AbstractControl): ValidationErrors | null {
    return this.payrollEmailShown() ? legacyEmailListValidator(EMAIL_SEPARATOR)(control) : null;
  }

  private reasonCommentsCheck(control: AbstractControl): ValidationErrors | null {
    return this.reasonCommentsRequired() && !String(control.value ?? '').trim() ? { reasonComments: true } : null;
  }
}
