import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors } from '@angular/forms';
import { Observable, filter, finalize } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { DateInputComponent } from '../../../../shared/components/form/date-input/date-input.component';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { toIsoDate } from '../../../../shared/utils/format';
import { ShiftTemplatesApiService } from '../services/shift-templates-api.service';
import { RecurrenceLookup, ShiftParameter, ShiftTechnician, ShiftTemplateRow, ShiftTemplateRowRequest, TemplateEditable } from '../models/shift-templates.models';
import {
  DISCARD_CHANGES_MESSAGE,
  END_DATE_BEFORE_START_MESSAGE,
  END_DATE_INVALID_MESSAGE,
  END_TIME_BEFORE_START_MESSAGE,
  END_TIME_INVALID_MESSAGE,
  MAX_COLUMN_VALUE,
  OVERLAP_MESSAGE,
  RECURRENCE_REQUIRED_MESSAGE,
  SAVED_MESSAGE,
  START_DATE_BEFORE_TODAY_MESSAGE,
  START_DATE_INVALID_MESSAGE,
  START_TIME_INVALID_MESSAGE,
  amountValidator,
  dateLimitError,
  normalizeTime,
  overlaps,
  toApiDate,
} from '../rules/shift-templates.rules';

export type ShiftTemplateDialogMode = 'create' | 'edit' | 'view';

export interface ShiftTemplateDialogData {
  mode: ShiftTemplateDialogMode;
  technician: ShiftTechnician;
  /** The Shift Parameter: a new row starts with its times, hours and costs. */
  parameter?: ShiftParameter | null;
  /** The row to edit or view. */
  row?: ShiftTemplateRow;
  /** The technician's other template rows: a recurrence cannot be in two rows with overlapping dates. */
  otherRows: ShiftTemplateRow[];
  recurrences: RecurrenceLookup[];
  /** The server date ("2026-03-10T00:00:00"). */
  today: string;
}

export type ShiftTemplateDialogResult = { kind: 'saved'; row: ShiftTemplateRow } | { kind: 'reload' };

type AmountName =
  | 'travelToHours'
  | 'travelFromHours'
  | 'travelMaxHours'
  | 'snapTimeHours'
  | 'costPerKm'
  | 'costPerHour'
  | 'costOvertime'
  | 'alternateTravelToHours'
  | 'overtimeHours';
type ControlName = AmountName | 'startDate' | 'endDate' | 'recurrence' | 'startTime' | 'endTime';

/** The hours and cost columns of the legacy grid, in its column order, with their headers. */
export const TEMPLATE_AMOUNTS: { name: AmountName; label: string }[] = [
  { name: 'travelToHours', label: 'Travel To Hrs' },
  { name: 'travelFromHours', label: 'Travel From Hrs' },
  { name: 'travelMaxHours', label: 'Travel Max Hrs' },
  { name: 'snapTimeHours', label: 'Snap Time Hrs' },
  { name: 'costPerKm', label: 'Cost Km' },
  { name: 'costPerHour', label: 'Cost Hrs' },
  { name: 'costOvertime', label: 'Cost OT' },
  { name: 'alternateTravelToHours', label: 'Alt Travel To Hrs' },
  { name: 'overtimeHours', label: 'OverTime Hrs' },
];

/** The fields the legacy grid disables on the current template (it started before today and ends after today). */
export const LOCKED_ON_CURRENT: ControlName[] = ['startDate', 'recurrence', 'startTime', 'endTime'];

const CONFLICT_MESSAGE = 'This template row was changed by another user after you opened it. Reload the technician to see the changes, then try again.';

/**
 * Add one template row (the legacy Add button) or change one (the legacy grid row). A new row starts today or later
 * with the times, hours and costs of the Shift Parameter. A row that ended before today is read-only; on the current
 * template only Sched End Dt, the hours and the costs can change. Read-only without the Update permission.
 */
@Component({
  selector: 'app-shift-template-form-dialog',
  imports: [AlertComponent, ButtonComponent, DateInputComponent, DialogShellComponent, FormFieldComponent, InputDirective, ReactiveFormsModule, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './shift-template-form-dialog.component.html',
})
export class ShiftTemplateFormDialogComponent {
  private readonly api = inject(ShiftTemplatesApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<ShiftTemplateDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<ShiftTemplateDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  /** What may change: everything for a new row, the legacy rule for an existing one, nothing in view mode. */
  readonly editable: TemplateEditable = this.mode === 'create' ? 'All' : this.mode === 'view' ? 'None' : (this.data.row?.editable ?? 'None');
  readonly readOnly = this.editable === 'None';
  readonly amounts = TEMPLATE_AMOUNTS;
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly today = toIsoDate(this.data.today);
  /** A new row starts today or later (the calendar does not offer earlier days). */
  readonly minStartDate = this.mode === 'create' ? this.today : null;

  readonly saving = signal(false);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);

  private readonly source = this.data.row;
  private readonly defaults = this.source ?? this.data.parameter;

  readonly recurrenceOptions = this.optionsOf(this.data.recurrences, this.source?.recurrence);

  readonly form = new FormGroup(
    {
      startDate: new FormControl<string | null>(this.source?.startDate ?? null, { validators: [(control: AbstractControl) => this.startDateCheck(control)] }),
      endDate: new FormControl<string | null>(this.source?.endDate ?? null, { validators: [(control: AbstractControl) => this.dateCheck(control, END_DATE_INVALID_MESSAGE)] }),
      recurrence: new FormControl((this.source?.recurrence ?? '').trim(), { nonNullable: true, validators: [(control: AbstractControl) => (String(control.value ?? '').trim() ? null : { message: RECURRENCE_REQUIRED_MESSAGE })] }),
      startTime: new FormControl(this.defaults?.startTime ?? '', { nonNullable: true, validators: [(control: AbstractControl) => (normalizeTime(control.value as string) ? null : { message: START_TIME_INVALID_MESSAGE })] }),
      endTime: new FormControl(this.defaults?.endTime ?? '', { nonNullable: true, validators: [(control: AbstractControl) => (normalizeTime(control.value as string) ? null : { message: END_TIME_INVALID_MESSAGE })] }),
      travelToHours: this.amountControl('travelToHours', 'Travel To Hrs'),
      travelFromHours: this.amountControl('travelFromHours', 'Travel From Hrs'),
      travelMaxHours: this.amountControl('travelMaxHours', 'Travel Max Hrs'),
      snapTimeHours: this.amountControl('snapTimeHours', 'Snap Time Hrs'),
      costPerKm: this.amountControl('costPerKm', 'Cost Km'),
      costPerHour: this.amountControl('costPerHour', 'Cost Hrs'),
      costOvertime: this.amountControl('costOvertime', 'Cost OT'),
      alternateTravelToHours: this.amountControl('alternateTravelToHours', 'Alt Travel To Hrs'),
      overtimeHours: this.amountControl('overtimeHours', 'OverTime Hrs'),
    },
    { validators: (group: AbstractControl) => this.pairCheck(group) },
  );

  readonly title = computed(() => {
    const technician = this.data.technician;
    const who = `${technician.employeeId} - ${technician.fullName}`;
    if (this.mode === 'create') return `New Template Row: ${who}`;
    return `${this.readOnly ? 'View' : 'Edit'} Template Row: ${who}`;
  });

  readonly description = computed(() => {
    if (this.mode === 'create') return 'The row starts today or later. Times, hours and costs come from the Shift Parameter.';
    if (this.editable === 'Limited') return 'This is the current template: only Sched End Dt, the hours and the costs can change.';
    if (this.readOnly && this.data.row?.editable === 'None') return 'This template row ended before today and cannot be changed.';
    return this.readOnly ? '' : 'Fields marked * are required.';
  });

  constructor() {
    if (this.readOnly) {
      this.form.disable({ emitEvent: false });
    } else if (this.editable === 'Limited') {
      for (const name of LOCKED_ON_CURRENT) this.form.controls[name].disable({ emitEvent: false });
    }
  }

  isLocked(name: ControlName): boolean {
    return this.form.controls[name].disabled;
  }

  errorOf(name: ControlName): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (typeof errors['amount'] === 'string') return errors['amount'];
    if (typeof errors['message'] === 'string') return errors['message'];
    const pair = this.form.errors ?? {};
    if (name === 'endDate' && typeof pair['dateOrder'] === 'string') return pair['dateOrder'];
    if (name === 'endTime' && typeof pair['timeOrder'] === 'string') return pair['timeOrder'];
    return null;
  }

  setRecurrence(value: string): void {
    const control = this.form.controls.recurrence;
    control.setValue(value);
    control.markAsDirty();
    control.markAsTouched();
  }

  /** Like the legacy masked cell: a valid time is shown as HH:MM when the field is left. */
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
    const payload = this.buildPayload();
    if (this.overlapsAnotherRow(payload)) {
      this.formError.set(OVERLAP_MESSAGE);
      return;
    }
    this.formError.set(null);
    this.conflict.set(false);
    const employeeId = this.data.technician.employeeId;
    const row = this.source;
    const request: Observable<ShiftTemplateRow> =
      this.mode === 'create' || !row ? this.api.createTemplate(employeeId, payload) : this.api.updateTemplate(employeeId, row.templateId, { ...payload, rowVersion: row.rowVersion });
    this.saving.set(true);
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success(SAVED_MESSAGE);
          this.dialogRef.close({ kind: 'saved', row: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /** The request body (locked fields included unchanged): dates as API dates, times as HH:MM, the code trimmed. */
  buildPayload(): ShiftTemplateRowRequest {
    const value = this.form.getRawValue();
    return {
      startDate: toApiDate(value.startDate),
      endDate: toApiDate(value.endDate),
      recurrence: value.recurrence.trim().toUpperCase(),
      startTime: normalizeTime(value.startTime) ?? value.startTime.trim(),
      endTime: normalizeTime(value.endTime) ?? value.endTime.trim(),
      travelToHours: value.travelToHours,
      travelFromHours: value.travelFromHours,
      travelMaxHours: value.travelMaxHours,
      snapTimeHours: value.snapTimeHours,
      costPerKm: value.costPerKm,
      costPerHour: value.costPerHour,
      costOvertime: value.costOvertime,
      alternateTravelToHours: value.alternateTravelToHours,
      overtimeHours: value.overtimeHours,
    };
  }

  /** Legacy ValidateTemplateRow: the same recurrence in another row of the technician with overlapping dates. */
  private overlapsAnotherRow(payload: ShiftTemplateRowRequest): boolean {
    const code = payload.recurrence;
    return this.data.otherRows.some(
      (other) => other.templateId !== this.source?.templateId && other.recurrence.trim().toUpperCase() === code && overlaps(payload.startDate ?? '', payload.endDate, other.startDate, other.endDate),
    );
  }

  private handleSaveError(error: unknown): void {
    const problem = toApiProblem(error);
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      const unmatched = applyProblemToForm(this.form, problem);
      this.formError.set(unmatched.length ? unmatched.join(' ') : 'Check the highlighted fields.');
      return;
    }
    if (problem.code === ProblemCodes.concurrencyConflict || problem.status === 404) {
      this.conflict.set(true);
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'The template row could not be saved. Try again.') + reference);
  }

  private amountControl(name: AmountName, caption: string): FormControl<number | null> {
    return new FormControl<number | null>(this.defaults?.[name] ?? 0, { validators: [amountValidator(caption, MAX_COLUMN_VALUE)] });
  }

  private startDateCheck(control: AbstractControl): ValidationErrors | null {
    const invalid = this.dateCheck(control, START_DATE_INVALID_MESSAGE);
    if (invalid) return invalid;
    // Legacy: only a new row is checked against today.
    return this.mode === 'create' && toIsoDate(control.value as string) < this.today ? { message: START_DATE_BEFORE_TODAY_MESSAGE } : null;
  }

  private dateCheck(control: AbstractControl, requiredMessage: string): ValidationErrors | null {
    const value = control.value as string | null;
    if (!toIsoDate(value)) return { message: requiredMessage };
    const limit = dateLimitError(value);
    return limit ? { message: limit } : null;
  }

  /** Legacy DatePeriod: an end equal to the start passes, an earlier one does not. */
  private pairCheck(group: AbstractControl): ValidationErrors | null {
    const errors: ValidationErrors = {};
    const start = toIsoDate(group.get('startDate')?.value as string | null);
    const end = toIsoDate(group.get('endDate')?.value as string | null);
    if (start && end && end < start) errors['dateOrder'] = END_DATE_BEFORE_START_MESSAGE;
    const from = normalizeTime(group.get('startTime')?.value as string);
    const to = normalizeTime(group.get('endTime')?.value as string);
    if (from && to && to < from) errors['timeOrder'] = END_TIME_BEFORE_START_MESSAGE;
    return Object.keys(errors).length ? errors : null;
  }

  private optionsOf(recurrences: RecurrenceLookup[], current: string | undefined): { value: string; label: string }[] {
    const options = recurrences.map((r) => ({ value: r.code.trim(), label: `${r.code.trim()} - ${r.description}` }));
    const code = (current ?? '').trim();
    return code && !options.some((o) => o.value === code) ? [{ value: code, label: code }, ...options] : options;
  }
}
