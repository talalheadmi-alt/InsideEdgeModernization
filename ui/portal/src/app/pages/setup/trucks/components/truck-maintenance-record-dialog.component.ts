import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable, catchError, filter, finalize, of } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { DateInputComponent } from '../../../../shared/components/form/date-input/date-input.component';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { LookupSelectComponent, LookupSource } from '../../../../shared/components/form/lookup-select/lookup-select.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { TextareaDirective } from '../../../../shared/components/ui/textarea/textarea.directive';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import {
  AMOUNT_RANGE_MESSAGE,
  DISCARD_CHANGES_MESSAGE,
  MAINTENANCE_DATE_MESSAGE,
  MAX_MILEAGE,
  MILEAGE_RANGE_MESSAGE,
  amountValidator,
  digitsOnly,
  digitsRangeValidator,
  employeeLookupSource,
  formatLegacyDate,
  isoDay,
  notAfterTodayValidator,
  numberOrNull,
  toLegacyText,
  trimmedOrNull,
} from '../rules/truck-form.rules';
import { TrucksApiService } from '../services/trucks-api.service';
import { TruckEmployeeOption, TruckMaintenanceDto, TruckMaintenanceSaveRequest } from '../models/trucks.models';

export type TruckMaintenanceRecordMode = 'create' | 'edit' | 'view';

export interface TruckMaintenanceRecordDialogData {
  truckId: number;
  mode: TruckMaintenanceRecordMode;
  record?: TruckMaintenanceDto;
}

export type TruckMaintenanceRecordResult = { kind: 'saved'; record: TruckMaintenanceDto } | { kind: 'missing' };

type ControlName = 'maintenanceDate' | 'mileage' | 'servicedBy' | 'maintenanceAmount' | 'purchaseOrderNumber' | 'comments' | 'driverEmployeeId' | 'approvedByEmployeeId';

const CONFLICT_MESSAGE = 'This maintenance record was changed by another user after you opened it. Close it and open it again to see the changes.';

/**
 * Add or edit one Truck Maintenance record (a row of the legacy TruckMaintain grid). Maint Date is required and not
 * later than today (legacy message 551); Mileage 0 to 2147483647; Serviced By (15) and PO Number (20) are upper case;
 * Maint Amt has 6 whole digits and 2 decimals and an empty amount is 0.00; Driver and Approved By are active
 * employees; Comments take 500 characters.
 */
@Component({
  selector: 'app-truck-maintenance-record-dialog',
  imports: [
    AlertComponent,
    ButtonComponent,
    DateInputComponent,
    DialogShellComponent,
    FormFieldComponent,
    InputDirective,
    LookupSelectComponent,
    ReactiveFormsModule,
    SpinnerComponent,
    TextareaDirective,
  ],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './truck-maintenance-record-dialog.component.html',
})
export class TruckMaintenanceRecordDialogComponent implements OnInit {
  private readonly api = inject(TrucksApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<TruckMaintenanceRecordResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);
  private readonly knownEmployees = new Map<number, TruckEmployeeOption>();

  readonly data = inject<TruckMaintenanceRecordDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly title = this.mode === 'create' ? 'New Maintenance Record' : this.mode === 'edit' ? 'Edit Maintenance Record' : 'View Maintenance Record';
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly today = isoDay(new Date());
  readonly saving = signal(false);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);

  readonly employeeSource: LookupSource = employeeLookupSource(
    (term) => this.api.employees(term).pipe(catchError(() => of<TruckEmployeeOption[]>([]))),
    (employeeId) => this.api.employee(employeeId),
    this.knownEmployees,
  );

  readonly form = new FormGroup({
    maintenanceDate: new FormControl<string | null>(null, { validators: [Validators.required, notAfterTodayValidator()] }),
    mileage: new FormControl('', { nonNullable: true, validators: [digitsRangeValidator(0, MAX_MILEAGE, 'mileageRange')] }),
    servicedBy: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(15)] }),
    maintenanceAmount: new FormControl('', { nonNullable: true, validators: [amountValidator()] }),
    purchaseOrderNumber: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(20)] }),
    driverEmployeeId: new FormControl<number | null>(null),
    approvedByEmployeeId: new FormControl<number | null>(null),
    comments: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(500)] }),
  });

  ngOnInit(): void {
    const record = this.data.record;
    // Legacy btnNew_Click: a new row starts with today's date.
    this.form.reset(
      record
        ? {
            maintenanceDate: record.maintenanceDate,
            mileage: record.mileage ? String(record.mileage) : '',
            servicedBy: record.servicedBy ?? '',
            maintenanceAmount: record.maintenanceAmount.toFixed(2),
            purchaseOrderNumber: record.purchaseOrderNumber ?? '',
            driverEmployeeId: record.driverEmployeeId ?? null,
            approvedByEmployeeId: record.approvedByEmployeeId ?? null,
            comments: record.comments ?? '',
          }
        : { maintenanceDate: `${this.today}T00:00:00` },
      { emitEvent: false },
    );
    if (this.readOnly) this.form.disable({ emitEvent: false });
  }

  errorOf(name: ControlName, label: string): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return `${label} is required.`;
    if (errors['maxlength']) return `Use at most ${(errors['maxlength'] as { requiredLength: number }).requiredLength} characters.`;
    if (errors['futureDate']) return MAINTENANCE_DATE_MESSAGE;
    if (errors['mileageRange']) return MILEAGE_RANGE_MESSAGE;
    if (errors['amountRange']) return AMOUNT_RANGE_MESSAGE;
    return null;
  }

  /** Maint Date of a read-only record in the legacy MM/dd/yyyy. */
  dateText(): string {
    return formatLegacyDate(this.form.controls.maintenanceDate.value);
  }

  /** The legacy Serviced By and PO Number cells are upper case and strip the characters < and >. */
  onText(event: Event, name: 'servicedBy' | 'purchaseOrderNumber'): void {
    this.rewrite(event, name, toLegacyText);
  }

  onMileage(event: Event): void {
    this.rewrite(event, 'mileage', digitsOnly);
  }

  onAmount(event: Event): void {
    this.rewrite(event, 'maintenanceAmount', (value) => value.replace(/[^\d.]/g, ''));
  }

  onComments(event: Event): void {
    this.rewrite(event, 'comments', (value) => value.replace(/[<>]/g, ''));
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
    if (this.saving() || this.readOnly) return;
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      this.formError.set('Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    this.conflict.set(false);
    const record = this.data.record;
    const payload = this.buildPayload();
    this.saving.set(true);
    const request: Observable<TruckMaintenanceDto> =
      this.mode === 'create' || !record
        ? this.api.createMaintenance(this.data.truckId, payload)
        : this.api.updateMaintenance(this.data.truckId, record.maintenanceDate, { ...payload, rowVersion: record.rowVersion });
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success('Truck Maintenance record saved.');
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /** The request body: text trimmed and upper-cased, an empty amount 0.00, an empty or 0 mileage null. */
  buildPayload(): TruckMaintenanceSaveRequest {
    const v = this.form.getRawValue();
    return {
      maintenanceDate: v.maintenanceDate ?? '',
      mileage: numberOrNull(v.mileage),
      servicedBy: trimmedOrNull(v.servicedBy.toUpperCase()),
      maintenanceAmount: Number(v.maintenanceAmount.trim() || '0'),
      purchaseOrderNumber: trimmedOrNull(v.purchaseOrderNumber.toUpperCase()),
      comments: trimmedOrNull(v.comments),
      driverEmployeeId: v.driverEmployeeId ? Number(v.driverEmployeeId) : null,
      approvedByEmployeeId: v.approvedByEmployeeId ? Number(v.approvedByEmployeeId) : null,
      rowVersion: null,
    };
  }

  private rewrite(event: Event, name: 'mileage' | 'servicedBy' | 'maintenanceAmount' | 'purchaseOrderNumber' | 'comments', change: (value: string) => string): void {
    const input = event.target as HTMLInputElement | HTMLTextAreaElement;
    const value = change(input.value);
    if (value !== input.value) {
      const position = Math.max(0, (input.selectionStart ?? value.length) - (input.value.length - value.length));
      input.value = value;
      input.setSelectionRange(position, position);
    }
    const control = this.form.controls[name];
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
      this.toasts.warning('This maintenance record no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    this.formError.set(problemMessage(problem, 'The maintenance record was not saved. Try again.'));
  }
}
