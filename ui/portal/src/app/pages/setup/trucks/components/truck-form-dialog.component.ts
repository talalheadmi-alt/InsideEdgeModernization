import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable, catchError, filter, finalize, forkJoin, of } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { DateInputComponent } from '../../../../shared/components/form/date-input/date-input.component';
import { FlagSwitchComponent } from '../../../../shared/components/form/flag-switch/flag-switch.component';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { LookupSelectComponent, LookupSource } from '../../../../shared/components/form/lookup-select/lookup-select.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { SwitchComponent } from '../../../../shared/components/ui/switch/switch.component';
import { TextareaDirective } from '../../../../shared/components/ui/textarea/textarea.directive';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import {
  CAP_NUMBER_RANGE_MESSAGE,
  DISCARD_CHANGES_MESSAGE,
  MAX_MILEAGE,
  MAX_REGISTRATION_DATE,
  MAX_SMALL_NUMBER,
  MILEAGE_RANGE_MESSAGE,
  MIN_REGISTRATION_DATE,
  REGISTRATION_DATE_MESSAGE,
  TRUCK_NUMBER_RANGE_MESSAGE,
  digitsOnly,
  digitsRangeValidator,
  employeeLookupSource,
  formatLegacyDate,
  numberOrNull,
  personName,
  registrationDateValidator,
  toLegacyText,
  trimmedOrNull,
  yearValidator,
} from '../rules/truck-form.rules';
import { TruckHistoryDialogComponent, TruckHistoryDialogData } from './truck-history-dialog.component';
import { TruckMaintenanceDialogComponent, TruckMaintenanceDialogData } from './truck-maintenance-dialog.component';
import { TrucksApiService } from '../services/trucks-api.service';
import { Flag, SubFormPermission, TruckDto, TruckEmployeeOption, TruckSaveRequest } from '../models/trucks.models';

export type TruckDialogMode = 'create' | 'edit' | 'view';

export interface TruckFormDialogData {
  mode: TruckDialogMode;
  truckId?: number;
  /** The legacy sub-form permission "TruckMaintain" of the user. */
  maintenancePermission?: SubFormPermission;
}

export type TruckFormDialogResult = { kind: 'saved'; record: TruckDto } | { kind: 'missing' };

const CONFLICT_MESSAGE = 'This truck was changed by another user after you opened it. Reload it to see the changes, then save again.';

type TextControl = 'vin' | 'keyNumber' | 'make' | 'model' | 'licensePlateNumber' | 'registrationNumber' | 'condition' | 'wexCardNumber';
type DigitControl = 'assignedTruckNumber' | 'year' | 'capNumber' | 'mileage';
type ControlName = TextControl | DigitControl | 'registrationExpireDate' | 'comments' | 'assignedEmployeeId';

/** Legacy message 20003: the employee picked in Assigned To already has another truck. */
export function reassignMessage(employee: TruckEmployeeOption): string {
  const name = personName(employee.lastName, employee.firstName) || String(employee.employeeId);
  return `${name} is already assigned to truck ${employee.assignedTruckNumber}. Assign this truck to the employee instead? Truck ${employee.assignedTruckNumber} will then have no employee.`;
}

/**
 * Add or edit one truck (read-only without the Update permission). Fields, captions and rules of legacy Trucks.cs:
 * Assigned Truck Num (1 to 32767, not used yet, set once), VIN and Mileage are required; Year is at most two years
 * ahead; Cap Num 0 to 32767; the text boxes are upper case. Assigned To lists the active employees; picking one who
 * already has a truck asks first; Unassign Employee leaves the truck without an employee. A saved truck opens its
 * Truck Maintenance (sub-form permission TruckMaintain) and History popups.
 */
@Component({
  selector: 'app-truck-form-dialog',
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
    SpinnerComponent,
    SwitchComponent,
    TextareaDirective,
  ],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './truck-form-dialog.component.html',
})
export class TruckFormDialogComponent implements OnInit {
  private readonly api = inject(TrucksApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogs = inject(DialogService);
  private readonly dialogRef = inject<DialogRef<TruckFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);
  /** Employees the dropdown has shown, with their truck (to ask before taking an employee from another truck). */
  private readonly knownEmployees = new Map<number, TruckEmployeeOption>();
  private previousEmployee: number | null = null;

  readonly data = inject<TruckFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly minRegistrationDate = MIN_REGISTRATION_DATE;
  readonly maxRegistrationDate = MAX_REGISTRATION_DATE;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly record = signal<TruckDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly maintenancePermission = signal<SubFormPermission>(this.data.maintenancePermission ?? 'None');

  readonly employeeSource: LookupSource = employeeLookupSource(
    (term) => this.api.employees(term).pipe(catchError(() => of<TruckEmployeeOption[]>([]))),
    (employeeId) => this.api.employee(employeeId),
    this.knownEmployees,
  );

  readonly form = new FormGroup({
    assignedTruckNumber: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, digitsRangeValidator(1, MAX_SMALL_NUMBER, 'truckRange')],
    }),
    vin: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(30)] }),
    keyNumber: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(10)] }),
    year: new FormControl('', { nonNullable: true, validators: [yearValidator()] }),
    make: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(25)] }),
    model: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(25)] }),
    capNumber: new FormControl('', { nonNullable: true, validators: [digitsRangeValidator(0, MAX_SMALL_NUMBER, 'capRange')] }),
    licensePlateNumber: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(8)] }),
    registrationNumber: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(20)] }),
    registrationExpireDate: new FormControl<string | null>(null, { validators: [registrationDateValidator()] }),
    mileage: new FormControl('', { nonNullable: true, validators: [Validators.required, digitsRangeValidator(0, MAX_MILEAGE, 'mileageRange')] }),
    condition: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(10)] }),
    wexCardNumber: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(20)] }),
    acIndicator: new FormControl<string>('Y', { nonNullable: true }),
    activeIndicator: new FormControl<string>('Y', { nonNullable: true }),
    gpsEnabled: new FormControl(false, { nonNullable: true }),
    comments: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(255)] }),
    assignedEmployeeId: new FormControl<number | null>(null),
    unassignEmployee: new FormControl(false, { nonNullable: true }),
  });

  readonly title = computed(() => {
    const record = this.record();
    if (this.mode === 'create') return 'New Truck';
    const number = record?.assignedTruckNumber ? ` ${record.assignedTruckNumber}` : '';
    return `${this.mode === 'edit' ? 'Edit' : 'View'} Truck${number}`;
  });
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDate));
  /** Legacy btnTruckMain / btnHistory: only for a saved truck; Truck Maintenance needs the sub-form permission. */
  readonly canOpenMaintenance = computed(() => !!this.record() && this.maintenancePermission() !== 'None');
  readonly canOpenHistory = computed(() => !!this.record());

  ngOnInit(): void {
    this.form.controls.assignedEmployeeId.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => this.onEmployeePicked(value));
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const record$: Observable<TruckDto | null> = this.data.truckId !== undefined && this.mode !== 'create' ? this.api.get(this.data.truckId) : of(null);
    const options$ =
      this.mode === 'create' || this.data.maintenancePermission
        ? of({ maintenancePermission: this.data.maintenancePermission ?? ('None' as SubFormPermission) })
        : this.api.options().pipe(catchError(() => of({ maintenancePermission: 'None' as SubFormPermission })));
    forkJoin({ record: record$, options: options$ })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ record, options }) => {
          this.maintenancePermission.set(options.maintenancePermission);
          this.initialize(record);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This truck no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The truck could not be loaded. Try again.'));
          }
        },
      });
  }

  private initialize(record: TruckDto | null): void {
    this.record.set(record);
    this.form.reset(undefined, { emitEvent: false });
    if (record?.assignedEmployeeId) {
      this.knownEmployees.set(record.assignedEmployeeId, {
        employeeId: record.assignedEmployeeId,
        lastName: record.assignedEmployeeLastName,
        firstName: record.assignedEmployeeFirstName,
        activeIndicator: record.assignedEmployeeActiveIndicator ?? 'Y',
        truckId: record.truckId,
        assignedTruckNumber: record.assignedTruckNumber,
        vin: record.vin,
      });
    }
    // Legacy ClearControls / ResetTrucks: a new truck starts with AC Indicator and Active checked and GPS Enabled unchecked.
    this.form.patchValue(
      record
        ? {
            assignedTruckNumber: record.assignedTruckNumber ? String(record.assignedTruckNumber) : '',
            vin: record.vin ?? '',
            keyNumber: record.keyNumber ?? '',
            year: record.year ? String(record.year) : '',
            make: record.make ?? '',
            model: record.model ?? '',
            capNumber: record.capNumber ? String(record.capNumber) : '',
            licensePlateNumber: record.licensePlateNumber ?? '',
            registrationNumber: record.registrationNumber ?? '',
            registrationExpireDate: record.registrationExpireDate ?? null,
            // Legacy TruckDetails shows a stored NULL mileage as 0.
            mileage: String(record.mileage ?? 0),
            condition: record.condition ?? '',
            wexCardNumber: record.wexCardNumber ?? '',
            acIndicator: record.acIndicator,
            activeIndicator: record.activeIndicator,
            gpsEnabled: record.gpsEnabled,
            comments: record.comments ?? '',
            assignedEmployeeId: record.assignedEmployeeId ?? null,
            unassignEmployee: false,
          }
        : { acIndicator: 'Y', activeIndicator: 'Y', gpsEnabled: false, unassignEmployee: false, registrationExpireDate: null, assignedEmployeeId: null },
      { emitEvent: false },
    );
    this.previousEmployee = record?.assignedEmployeeId ?? null;
    if (this.readOnly) {
      this.form.disable({ emitEvent: false });
    } else if (record) {
      // Legacy TruckDetails disables Assigned Truck Num of a saved truck.
      this.form.controls.assignedTruckNumber.disable({ emitEvent: false });
    }
    this.form.markAsPristine();
    this.form.markAsUntouched();
    this.form.updateValueAndValidity({ emitEvent: false });
  }

  errorOf(name: ControlName, label: string): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return `${label} is required.`;
    if (errors['maxlength']) return `Use at most ${(errors['maxlength'] as { requiredLength: number }).requiredLength} characters.`;
    if (errors['truckRange']) return TRUCK_NUMBER_RANGE_MESSAGE;
    if (errors['truckExists']) return `Truck number ${errors['truckExists'] as string} already exists.`;
    if (errors['capRange']) return CAP_NUMBER_RANGE_MESSAGE;
    if (errors['mileageRange']) return MILEAGE_RANGE_MESSAGE;
    if (errors['yearRange']) return `Enter a year from 1 to ${errors['yearRange'] as number}.`;
    if (errors['registrationRange']) return REGISTRATION_DATE_MESSAGE;
    return null;
  }

  /** The legacy text boxes are CharacterCasing.Upper and strip the characters < and >. */
  onText(event: Event, name: TextControl): void {
    this.rewrite(event, name, toLegacyText);
  }

  /** The legacy numeric boxes take digits only; Assigned Truck Num also refuses a leading 0. */
  onDigits(event: Event, name: DigitControl): void {
    this.rewrite(event, name, (value) => (name === 'assignedTruckNumber' ? digitsOnly(value).replace(/^0+/, '') : digitsOnly(value)));
  }

  onComments(event: Event): void {
    this.rewrite(event, 'comments', (value) => value.replace(/[<>]/g, ''));
  }

  setFlag(name: 'gpsEnabled', checked: boolean): void {
    const control = this.form.controls[name];
    if (control.value === checked) return;
    control.setValue(checked);
    control.markAsDirty();
  }

  /** Legacy chkUnassign: clears Assigned To and ID and disables the dropdown; unchecking enables it again. */
  setUnassign(checked: boolean): void {
    const unassign = this.form.controls.unassignEmployee;
    if (unassign.value === checked) return;
    unassign.setValue(checked);
    unassign.markAsDirty();
    const employee = this.form.controls.assignedEmployeeId;
    if (checked) {
      employee.setValue(null, { emitEvent: false });
      this.previousEmployee = null;
      employee.disable({ emitEvent: false });
    } else {
      employee.enable({ emitEvent: false });
    }
  }

  /** Legacy txtAssTruckNum_Leave: a new truck cannot take a truck number that exists. */
  checkTruckNumber(): void {
    const control = this.form.controls.assignedTruckNumber;
    if (this.mode !== 'create' || control.invalid || !control.value) return;
    const number = control.value;
    this.api
      .list({ page: 1, pageSize: 1, searchBy: 'truckNumber', search: number })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (page) => {
          if (page.totalCount > 0 && control.value === number) {
            control.setErrors({ ...(control.errors ?? {}), truckExists: number });
            control.markAsTouched();
          }
        },
        error: () => undefined,
      });
  }

  /** Reg Exp Date of a read-only truck in the legacy MM/dd/yyyy. */
  registrationDateText(): string {
    return formatLegacyDate(this.form.controls.registrationExpireDate.value);
  }

  /** The employee id shown next to Assigned To (legacy txtID). */
  employeeIdText(): string {
    const value = this.form.controls.assignedEmployeeId.value;
    return value ? String(value) : '';
  }

  openMaintenance(): void {
    const record = this.record();
    if (!record || !this.canOpenMaintenance()) return;
    this.dialogs.open<void, TruckMaintenanceDialogData>(TruckMaintenanceDialogComponent, {
      data: { truckId: record.truckId, truckNumber: record.assignedTruckNumber ?? null, permission: this.maintenancePermission() },
      size: 'xl',
      ariaLabel: 'Truck Maintenance',
    });
  }

  openHistory(): void {
    const record = this.record();
    if (!record) return;
    this.dialogs.open<void, TruckHistoryDialogData>(TruckHistoryDialogComponent, {
      data: { truckId: record.truckId, truckNumber: record.assignedTruckNumber ?? null },
      size: 'xl',
      ariaLabel: 'Truck History',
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
    const request: Observable<TruckDto> =
      this.mode === 'create' || !record
        ? this.api.create({ ...payload, assignedTruckNumber: Number(this.form.controls.assignedTruckNumber.value) })
        : this.api.update(record.truckId, { ...payload, rowVersion: record.rowVersion });
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success('Truck record saved.');
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /** The request body: text trimmed and upper-cased, blank and 0 as null, Unassign Employee as no employee. */
  buildPayload(): TruckSaveRequest {
    const v = this.form.getRawValue();
    const upper = (value: string): string | null => trimmedOrNull(value.toUpperCase());
    return {
      vin: (upper(v.vin) ?? '').trim(),
      keyNumber: upper(v.keyNumber),
      year: numberOrNull(v.year),
      make: upper(v.make),
      model: upper(v.model),
      capNumber: numberOrNull(v.capNumber),
      licensePlateNumber: upper(v.licensePlateNumber),
      registrationNumber: upper(v.registrationNumber),
      registrationExpireDate: v.registrationExpireDate || null,
      mileage: Number(v.mileage.trim() || '0'),
      condition: upper(v.condition),
      wexCardNumber: upper(v.wexCardNumber),
      acIndicator: (v.acIndicator === 'N' ? 'N' : 'Y') as Flag,
      activeIndicator: (v.activeIndicator === 'N' ? 'N' : 'Y') as Flag,
      gpsEnabled: v.gpsEnabled,
      comments: trimmedOrNull(v.comments),
      assignedEmployeeId: v.unassignEmployee || !v.assignedEmployeeId ? null : Number(v.assignedEmployeeId),
    };
  }

  /** Legacy cmbAssEmp_SelectedIndexChanged: an employee who has another truck is reassigned only after a confirmation. */
  private onEmployeePicked(value: number | string | null): void {
    const employeeId = value === null || value === '' ? null : Number(value);
    const previous = this.previousEmployee;
    if (employeeId === previous) return;
    const picked = employeeId === null ? undefined : this.knownEmployees.get(employeeId);
    const truckId = this.record()?.truckId ?? null;
    if (picked?.assignedTruckNumber && picked.truckId !== truckId) {
      this.confirmations
        .confirm({ title: 'Reassign the employee?', message: reassignMessage(picked), confirmLabel: 'Assign' })
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe((confirmed) => {
          if (confirmed) {
            this.previousEmployee = employeeId;
          } else {
            this.form.controls.assignedEmployeeId.setValue(previous, { emitEvent: false });
          }
        });
      return;
    }
    this.previousEmployee = employeeId;
  }

  private rewrite(event: Event, name: ControlName, change: (value: string) => string): void {
    const input = event.target as HTMLInputElement | HTMLTextAreaElement;
    const value = change(input.value);
    if (value !== input.value) {
      const position = Math.max(0, (input.selectionStart ?? value.length) - (input.value.length - value.length));
      input.value = value;
      input.setSelectionRange(position, position);
    }
    const control = this.form.controls[name] as FormControl<string>;
    if (control.value !== value) control.setValue(value);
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
      this.toasts.warning('This truck no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'Truck record not saved. Try again.') + reference);
  }
}
