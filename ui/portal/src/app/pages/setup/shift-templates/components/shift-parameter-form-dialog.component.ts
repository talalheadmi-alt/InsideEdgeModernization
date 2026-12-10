import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors } from '@angular/forms';
import { Observable, filter, finalize } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { FlagSwitchComponent } from '../../../../shared/components/form/flag-switch/flag-switch.component';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { ShiftTemplatesApiService } from '../services/shift-templates-api.service';
import { ShiftParameter, ShiftParameterRequest, ShiftTechnician } from '../models/shift-templates.models';
import {
  DISCARD_CHANGES_MESSAGE,
  END_TIME_BEFORE_START_MESSAGE,
  END_TIME_INVALID_MESSAGE,
  MAX_PARAMETER_COST,
  MAX_PARAMETER_HOURS,
  SAVED_MESSAGE,
  START_TIME_INVALID_MESSAGE,
  amountValidator,
  normalizeTime,
} from '../rules/shift-templates.rules';

export type ShiftParameterDialogMode = 'create' | 'edit' | 'view';

export interface ShiftParameterDialogData {
  mode: ShiftParameterDialogMode;
  technician: ShiftTechnician;
  /** The parameter to edit or view. */
  parameter?: ShiftParameter | null;
  /** The technician's ARS Valid Ind (employee.emp_360_valid_ind). */
  arsValidIndicator: string;
}

export type ShiftParameterDialogResult = { kind: 'saved'; parameter: ShiftParameter } | { kind: 'reload' };

type AmountName = 'travelFromHours' | 'travelToHours' | 'travelMaxHours' | 'alternateTravelToHours' | 'snapTimeHours' | 'overtimeHours' | 'costPerKm' | 'costPerHour' | 'costOvertime';
type ControlName = AmountName | 'startTime' | 'endTime' | 'arsValidIndicator';

export interface AmountField {
  name: AmountName;
  /** The legacy label of the box. */
  label: string;
  /** The caption of the legacy messages. */
  caption: string;
  maximum: number;
}

/** The hours boxes of the legacy Shift Parameter group (TNumericUpDown, 0 to 24, 2 decimals), in the legacy tab order. */
export const PARAMETER_HOURS: AmountField[] = [
  { name: 'travelFromHours', label: 'Travel From Hrs', caption: 'Travel From Hrs', maximum: MAX_PARAMETER_HOURS },
  { name: 'travelToHours', label: 'Travel To Hrs', caption: 'Travel To Hrs', maximum: MAX_PARAMETER_HOURS },
  { name: 'travelMaxHours', label: 'Travel Max Hrs', caption: 'Travel Max Hrs', maximum: MAX_PARAMETER_HOURS },
  { name: 'alternateTravelToHours', label: 'Alt Travel To Hrs', caption: 'Alt Travel To Hrs', maximum: MAX_PARAMETER_HOURS },
  { name: 'snapTimeHours', label: 'SnapTime', caption: 'Snap Time Hrs', maximum: MAX_PARAMETER_HOURS },
  { name: 'overtimeHours', label: 'OverTime Hrs', caption: 'OverTime Hrs', maximum: MAX_PARAMETER_HOURS },
];

/** The cost boxes of the legacy Shift Parameter group (CurrencyTextBox, 0 to 9999.99). */
export const PARAMETER_COSTS: AmountField[] = [
  { name: 'costPerKm', label: 'Cost Km', caption: 'Cost Km', maximum: MAX_PARAMETER_COST },
  { name: 'costPerHour', label: 'Cost Hrs', caption: 'Cost Hrs', maximum: MAX_PARAMETER_COST },
  { name: 'costOvertime', label: 'Cost OT', caption: 'Cost OT', maximum: MAX_PARAMETER_COST },
];

const CONFLICT_MESSAGE = 'This Shift Parameter was changed by another user after you opened it. Reload the technician to see the changes, then try again.';

function amountControl(field: AmountField, value: number): FormControl<number | null> {
  return new FormControl<number | null>(value, { validators: [amountValidator(field.caption, field.maximum)] });
}

function timeControl(message: string, value: string): FormControl<string> {
  return new FormControl(value, { nonNullable: true, validators: [(control: AbstractControl) => (normalizeTime(control.value as string) ? null : { time: message })] });
}

/**
 * Add or change the Shift Parameter of a technician (the legacy "Shift Parameter" group with its Add button): the
 * default times, hours and costs that new template rows copy, and the technician's ARS Valid Ind. A new parameter
 * starts with zeros and ARS Valid Ind N, like the legacy AddParamRow. Read-only without the Update permission.
 */
@Component({
  selector: 'app-shift-parameter-form-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, FlagSwitchComponent, FormFieldComponent, InputDirective, ReactiveFormsModule, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './shift-parameter-form-dialog.component.html',
})
export class ShiftParameterFormDialogComponent {
  private readonly api = inject(ShiftTemplatesApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<ShiftParameterDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<ShiftParameterDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly hours = PARAMETER_HOURS;
  readonly costs = PARAMETER_COSTS;
  readonly conflictMessage = CONFLICT_MESSAGE;

  readonly saving = signal(false);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);

  private readonly source = this.data.parameter;

  readonly form = new FormGroup(
    {
      travelFromHours: amountControl(PARAMETER_HOURS[0], this.source?.travelFromHours ?? 0),
      travelToHours: amountControl(PARAMETER_HOURS[1], this.source?.travelToHours ?? 0),
      travelMaxHours: amountControl(PARAMETER_HOURS[2], this.source?.travelMaxHours ?? 0),
      alternateTravelToHours: amountControl(PARAMETER_HOURS[3], this.source?.alternateTravelToHours ?? 0),
      snapTimeHours: amountControl(PARAMETER_HOURS[4], this.source?.snapTimeHours ?? 0),
      overtimeHours: amountControl(PARAMETER_HOURS[5], this.source?.overtimeHours ?? 0),
      costPerKm: amountControl(PARAMETER_COSTS[0], this.source?.costPerKm ?? 0),
      costPerHour: amountControl(PARAMETER_COSTS[1], this.source?.costPerHour ?? 0),
      costOvertime: amountControl(PARAMETER_COSTS[2], this.source?.costOvertime ?? 0),
      startTime: timeControl(START_TIME_INVALID_MESSAGE, this.source?.startTime ?? ''),
      endTime: timeControl(END_TIME_INVALID_MESSAGE, this.source?.endTime ?? ''),
      // Legacy AddParamRow: a new parameter has emp_360_valid_ind = N.
      arsValidIndicator: new FormControl(this.mode === 'create' ? 'N' : (this.data.arsValidIndicator || 'N').trim().toUpperCase(), { nonNullable: true }),
    },
    { validators: (group: AbstractControl) => this.timeOrder(group) },
  );

  readonly title = computed(() => {
    const technician = this.data.technician;
    const who = `${technician.employeeId} - ${technician.fullName}`;
    if (this.mode === 'create') return `New Shift Parameter: ${who}`;
    return `${this.mode === 'edit' ? 'Edit' : 'View'} Shift Parameter: ${who}`;
  });
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.source?.lastUpdateDate));

  constructor() {
    if (this.readOnly) this.form.disable({ emitEvent: false });
  }

  errorOf(name: ControlName): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (typeof errors['amount'] === 'string') return errors['amount'];
    if (typeof errors['time'] === 'string') return errors['time'];
    return name === 'endTime' ? ((this.form.errors?.['timeOrder'] as string | undefined) ?? null) : null;
  }

  /** Like the legacy masked box: a valid time is shown as HH:MM when the field is left. */
  formatTime(name: 'startTime' | 'endTime'): void {
    const control = this.form.controls[name];
    const time = normalizeTime(control.value);
    if (time && time !== control.value) control.setValue(time);
    control.markAsTouched();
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

  reload(): void {
    this.dialogRef.close({ kind: 'reload' });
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
    const employeeId = this.data.technician.employeeId;
    const payload = this.buildPayload();
    const request: Observable<ShiftParameter> =
      this.mode === 'create' || !this.source ? this.api.createParameter(employeeId, payload) : this.api.updateParameter(employeeId, { ...payload, rowVersion: this.source.rowVersion });
    this.saving.set(true);
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (parameter) => {
          this.toasts.success(SAVED_MESSAGE);
          this.dialogRef.close({ kind: 'saved', parameter });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /** The request body: times as HH:MM, the amounts as entered (the server rounds them to 2 decimals). */
  buildPayload(): ShiftParameterRequest {
    const value = this.form.getRawValue();
    return {
      travelFromHours: value.travelFromHours,
      travelToHours: value.travelToHours,
      travelMaxHours: value.travelMaxHours,
      alternateTravelToHours: value.alternateTravelToHours,
      startTime: normalizeTime(value.startTime) ?? value.startTime.trim(),
      endTime: normalizeTime(value.endTime) ?? value.endTime.trim(),
      snapTimeHours: value.snapTimeHours,
      overtimeHours: value.overtimeHours,
      costPerKm: value.costPerKm,
      costPerHour: value.costPerHour,
      costOvertime: value.costOvertime,
      arsValidIndicator: value.arsValidIndicator === 'Y' ? 'Y' : 'N',
    };
  }

  private handleSaveError(error: unknown): void {
    const problem = toApiProblem(error);
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      const unmatched = applyProblemToForm(this.form, problem);
      this.formError.set(unmatched.length ? unmatched.join(' ') : 'Check the highlighted fields.');
      return;
    }
    if (problem.code === ProblemCodes.concurrencyConflict || problem.code === ProblemCodes.duplicate || problem.status === 404) {
      this.conflict.set(true);
      if (problem.code === ProblemCodes.duplicate) this.formError.set(problemMessage(problem));
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'The Shift Parameter could not be saved. Try again.') + reference);
  }

  private timeOrder(group: AbstractControl): ValidationErrors | null {
    const start = normalizeTime(group.get('startTime')?.value as string);
    const end = normalizeTime(group.get('endTime')?.value as string);
    return start && end && end < start ? { timeOrder: END_TIME_BEFORE_START_MESSAGE } : null;
  }
}
