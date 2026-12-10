import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ToastService } from '../../../../core/services/toast.service';
import { DateInputComponent } from '../../../../shared/components/form/date-input/date-input.component';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { toIsoDate } from '../../../../shared/utils/format';
import { ShiftTemplatesApiService } from '../services/shift-templates-api.service';
import { AddTemplateRequest, RecurrenceLookup, ShiftTechnician, ShiftTemplateDetails } from '../models/shift-templates.models';
import {
  CURRENT_TEMPLATE_NOTE,
  NEW_END_NOT_AFTER_START_MESSAGE,
  NEW_END_REQUIRED_MESSAGE,
  NEW_START_BEFORE_TODAY_MESSAGE,
  NEW_START_REQUIRED_MESSAGE,
  NO_RECURRENCE_MESSAGE,
  SAVED_MESSAGE,
  dateLimitError,
  toApiDate,
} from '../rules/shift-templates.rules';

export interface ShiftTemplateDatesDialogData {
  technician: ShiftTechnician;
  /** The active recurrences: Add Template creates one row for each one that stays ticked. */
  recurrences: RecurrenceLookup[];
  /** A template is valid today (legacy bTempValid): the popup shows its note. */
  currentTemplate: boolean;
  /** The server date ("2026-03-10T00:00:00"). */
  today: string;
}

export type ShiftTemplateDatesDialogResult = { kind: 'saved'; details: ShiftTemplateDetails } | { kind: 'reload' };

/**
 * The legacy Add Template button and its "Enter Template Dates" popup (ShiftTemplatePopUp): a new template from the
 * start date to the end date with one row per recurrence and the Shift Parameter values. The current template ends the
 * day before the new start date. The legacy screen then let unsaved rows be deleted; here the recurrences that should
 * get no row are unticked before OK.
 */
@Component({
  selector: 'app-shift-template-dates-dialog',
  imports: [AlertComponent, ButtonComponent, DateInputComponent, DialogShellComponent, FormFieldComponent, ReactiveFormsModule, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './shift-template-dates-dialog.component.html',
})
export class ShiftTemplateDatesDialogComponent {
  private readonly api = inject(ShiftTemplatesApiService);
  private readonly toasts = inject(ToastService);
  private readonly dialogRef = inject<DialogRef<ShiftTemplateDatesDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<ShiftTemplateDatesDialogData>(DIALOG_DATA);
  readonly note = CURRENT_TEMPLATE_NOTE;
  readonly today = toIsoDate(this.data.today);

  readonly saving = signal(false);
  readonly formError = signal<string | null>(null);
  readonly recurrenceError = signal<string | null>(null);
  readonly picked = signal<ReadonlySet<string>>(new Set(this.data.recurrences.map((r) => r.code.trim())));
  readonly submitted = signal(false);

  readonly form = new FormGroup({
    startDate: new FormControl<string | null>(null),
    endDate: new FormControl<string | null>(null),
  });

  readonly title = `Enter Template Dates: ${this.data.technician.employeeId} - ${this.data.technician.fullName}`;

  isPicked(code: string): boolean {
    return this.picked().has(code.trim());
  }

  toggle(code: string, checked: boolean): void {
    const next = new Set(this.picked());
    if (checked) next.add(code.trim());
    else next.delete(code.trim());
    this.picked.set(next);
    if (next.size) this.recurrenceError.set(null);
  }

  /** The legacy popup checks, in its order: Start Date, Start Date >= today, End Date, End Date > Start Date. */
  errorOf(name: 'startDate' | 'endDate'): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!this.submitted()) return null;
    const start = toIsoDate(this.form.controls.startDate.value);
    const end = toIsoDate(this.form.controls.endDate.value);
    if (name === 'startDate') {
      if (!start) return NEW_START_REQUIRED_MESSAGE;
      if (start < this.today) return NEW_START_BEFORE_TODAY_MESSAGE;
      return dateLimitError(start);
    }
    if (!end) return NEW_END_REQUIRED_MESSAGE;
    if (start && end <= start) return NEW_END_NOT_AFTER_START_MESSAGE;
    return dateLimitError(end);
  }

  cancel(): void {
    this.dialogRef.close();
  }

  ok(): void {
    if (this.saving()) return;
    this.submitted.set(true);
    const invalid = !!this.errorOf('startDate') || !!this.errorOf('endDate');
    this.recurrenceError.set(this.picked().size ? null : NO_RECURRENCE_MESSAGE);
    if (invalid || this.recurrenceError()) return;
    this.formError.set(null);
    this.saving.set(true);
    this.api
      .addTemplate(this.data.technician.employeeId, this.buildPayload())
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (details) => {
          this.toasts.success(SAVED_MESSAGE);
          this.dialogRef.close({ kind: 'saved', details });
        },
        error: (error: unknown) => this.handleError(error),
      });
  }

  /** The dates as API dates and the ticked recurrences in the order of the list. */
  buildPayload(): AddTemplateRequest {
    const value = this.form.getRawValue();
    return {
      startDate: toApiDate(value.startDate),
      endDate: toApiDate(value.endDate),
      recurrences: this.data.recurrences.map((r) => r.code.trim()).filter((code) => this.picked().has(code)),
    };
  }

  private handleError(error: unknown): void {
    const problem = toApiProblem(error);
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      const { recurrences, ...fields } = problem.errors;
      if (recurrences?.length) this.recurrenceError.set(recurrences[0]);
      const unmatched = applyProblemToForm(this.form, { ...problem, errors: fields });
      this.formError.set(unmatched.length ? unmatched.join(' ') : null);
      return;
    }
    if (problem.code === ProblemCodes.concurrencyConflict || problem.status === 404) {
      this.formError.set('The templates of this technician were changed by another user. Close this window and reload the technician, then try again.');
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'The template could not be added. Try again.') + reference);
  }
}
