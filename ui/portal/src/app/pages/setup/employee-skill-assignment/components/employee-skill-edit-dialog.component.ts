import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors } from '@angular/forms';
import { filter, finalize } from 'rxjs';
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
import { EmployeeSkillAssignmentApiService } from '../services/employee-skill-assignment-api.service';
import { EmployeeSkillAssignment, ProficiencyLookup } from '../models/employee-skill-assignment.models';
import { SAVED_MESSAGE, dateLimitError, dateRangeError, proficiencyText, toApiDate } from '../rules/employee-skill-assignment.rules';

export type SkillEditDialogMode = 'edit' | 'view';

export interface SkillEditDialogData {
  mode: SkillEditDialogMode;
  assignment: EmployeeSkillAssignment;
  proficiencies: ProficiencyLookup[];
}

export type SkillEditDialogResult = { kind: 'saved' } | { kind: 'reload' };

export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
const CONFLICT_MESSAGE = 'This skill was changed or removed by another user after you opened it. Reload the list to see the changes, then try again.';

type ControlName = 'proficiency' | 'startDate' | 'endDate';

/** Change the proficiency and the start and end dates of one assigned skill (the editable columns of the legacy grid). */
@Component({
  selector: 'app-employee-skill-edit-dialog',
  imports: [AlertComponent, ButtonComponent, DateInputComponent, DialogShellComponent, FormFieldComponent, ReactiveFormsModule, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './employee-skill-edit-dialog.component.html',
})
export class EmployeeSkillEditDialogComponent {
  private readonly api = inject(EmployeeSkillAssignmentApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<SkillEditDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<SkillEditDialogData>(DIALOG_DATA);
  readonly readOnly = this.data.mode === 'view';
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly saving = signal(false);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);

  readonly proficiencyOptions = this.data.proficiencies.map((p) => ({ value: String(p.value), label: p.label }));

  readonly form = new FormGroup(
    {
      proficiency: new FormControl(String(this.data.assignment.proficiency), { nonNullable: true }),
      startDate: new FormControl<string | null>(this.data.assignment.startDate ?? null),
      endDate: new FormControl<string | null>(this.data.assignment.endDate ?? null),
    },
    { validators: (group: AbstractControl) => this.rangeCheck(group) },
  );

  readonly title = computed(() => {
    const a = this.data.assignment;
    return `${this.readOnly ? 'View' : 'Edit'} Skill: ${a.employeeName} (${a.employeeId}) - ${a.skillCode.trim()}`;
  });
  readonly proficiencyText = proficiencyText(this.data.assignment.proficiency);

  constructor() {
    if (this.readOnly) this.form.disable({ emitEvent: false });
  }

  errorOf(name: ControlName): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    if (name !== 'proficiency') {
      const limit = dateLimitError(control.value);
      if (limit) return limit;
    }
    return name === 'endDate' ? (this.form.errors?.['range'] as string | undefined) ?? null : null;
  }

  setProficiency(value: string): void {
    this.form.controls.proficiency.setValue(value);
    this.form.controls.proficiency.markAsDirty();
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
    const value = this.form.getRawValue();
    if (this.form.invalid || dateLimitError(value.startDate) || dateLimitError(value.endDate)) {
      this.formError.set('Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    this.conflict.set(false);
    const assignment = this.data.assignment;
    this.saving.set(true);
    this.api
      .save({
        changes: [
          {
            mode: 'U',
            employeeId: assignment.employeeId,
            skillCode: assignment.skillCode.trim(),
            proficiency: Number(value.proficiency),
            startDate: toApiDate(value.startDate),
            endDate: toApiDate(value.endDate),
            rowVersion: assignment.rowVersion,
          },
        ],
      })
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success(SAVED_MESSAGE);
          this.dialogRef.close({ kind: 'saved' });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  private handleSaveError(error: unknown): void {
    const problem = toApiProblem(error);
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      // "changes[0].EndDate" is the control "endDate"; messages of the list itself ("changes") stay form-level.
      const errors: Record<string, string[]> = {};
      for (const [field, messages] of Object.entries(problem.errors)) {
        const name = field.replace(/^changes\[0\]\./i, '');
        errors[name === field ? field : name.charAt(0).toLowerCase() + name.slice(1)] = messages;
      }
      const unmatched = applyProblemToForm(this.form, { ...problem, errors });
      this.formError.set(unmatched.length ? unmatched.join(' ') : 'Check the highlighted fields.');
      return;
    }
    if (problem.code === ProblemCodes.concurrencyConflict) {
      this.conflict.set(true);
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'The skill could not be saved. Try again.') + reference);
  }

  private rangeCheck(group: AbstractControl): ValidationErrors | null {
    const message = dateRangeError(group.get('startDate')?.value as string | null, group.get('endDate')?.value as string | null);
    return message ? { range: message } : null;
  }
}
