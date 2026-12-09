import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ToastService } from '../../../../core/services/toast.service';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatPhone } from '../../employee-phone-numbers/rules/employee-phone-numbers.rules';
import { EmployeeSkillAssignmentApiService } from '../services/employee-skill-assignment-api.service';
import { ProficiencyLookup, SkillCandidate, SkillChange, SkillFilter, SkillLookup } from '../models/employee-skill-assignment.models';
import {
  ALREADY_ADDED_MESSAGE,
  DEFAULT_PROFICIENCY,
  MAX_DATE,
  MIN_DATE,
  SAVED_MESSAGE,
  SELECT_ROW_TO_ADD_MESSAGE,
  SELECT_SKILL_MESSAGE,
  dateRangeError,
  toApiDate,
} from '../rules/employee-skill-assignment.rules';

export interface SkillAddDialogData {
  /** The search of the list (employee, dispatch zone, region, employee type); the skill is chosen here. */
  filter: SkillFilter;
  skills: SkillLookup[];
  proficiencies: ProficiencyLookup[];
}

export type SkillAddDialogResult = { kind: 'saved'; added: number };

/** One employee of the pop-up list with the choices made for it. */
export interface CandidateRow {
  candidate: SkillCandidate;
  selected: boolean;
  startDate: string;
  endDate: string;
  error: string | null;
}

/**
 * Add a skill to employees (legacy EmpSkillAssignmentPopUp): choose an active skill and a proficiency (default 1.0), tick the
 * employees that do not have the skill yet, optionally set a start and end date for each, and press OK.
 */
@Component({
  selector: 'app-employee-skill-add-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, InputDirective, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './employee-skill-add-dialog.component.html',
})
export class EmployeeSkillAddDialogComponent {
  private readonly api = inject(EmployeeSkillAssignmentApiService);
  private readonly toasts = inject(ToastService);
  private readonly dialogRef = inject<DialogRef<SkillAddDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<SkillAddDialogData>(DIALOG_DATA);
  readonly minDate = MIN_DATE;
  readonly maxDate = MAX_DATE;
  readonly skillOptions = this.data.skills
    .filter((skill) => skill.activeIndicator.trim().toUpperCase() === 'Y')
    .map((skill) => ({ value: skill.code.trim(), label: `${skill.code.trim()} - ${skill.description}` }));
  readonly proficiencyOptions = this.data.proficiencies.map((p) => ({ value: String(p.value), label: p.label }));

  readonly skill = signal('');
  readonly proficiency = signal(String(DEFAULT_PROFICIENCY));
  readonly rows = signal<CandidateRow[]>([]);
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly selectedCount = computed(() => this.rows().filter((row) => row.selected).length);
  readonly allSelected = computed(() => this.rows().length > 0 && this.rows().every((row) => row.selected));

  setSkill(code: string): void {
    this.skill.set(code);
    this.rows.set([]);
    this.error.set(null);
    this.loading.set(true);
    this.api
      .candidates({ ...this.data.filter, skillCode: code })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (candidates) => this.rows.set(candidates.map((candidate) => ({ candidate, selected: false, startDate: '', endDate: '', error: null }))),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The employees could not be loaded.')),
      });
  }

  setProficiency(value: string): void {
    this.proficiency.set(value);
  }

  phone(row: CandidateRow): string {
    return formatPhone(row.candidate.phone, row.candidate.phoneMask);
  }

  toggle(index: number, selected: boolean): void {
    this.update(index, { selected });
  }

  /** Legacy Select All / UnSelect All. */
  toggleAll(): void {
    const selected = !this.allSelected();
    this.rows.update((rows) => rows.map((row) => ({ ...row, selected })));
  }

  setDate(index: number, field: 'startDate' | 'endDate', event: Event): void {
    this.update(index, { [field]: (event.target as HTMLInputElement).value, error: null });
  }

  cancel(): void {
    this.dialogRef.close();
  }

  /** Legacy OK: the ticked employees get the skill. */
  save(): void {
    if (this.saving()) return;
    if (!this.skill()) {
      this.error.set(SELECT_SKILL_MESSAGE);
      return;
    }
    const chosen = this.rows().filter((row) => row.selected);
    if (!chosen.length) {
      this.error.set(SELECT_ROW_TO_ADD_MESSAGE);
      return;
    }
    let invalid = false;
    this.rows.update((rows) =>
      rows.map((row) => {
        const message = row.selected ? dateRangeError(row.startDate, row.endDate) : null;
        invalid ||= message !== null;
        return { ...row, error: message };
      }),
    );
    if (invalid) {
      this.error.set('Check the highlighted rows.');
      return;
    }
    this.error.set(null);
    const changes: SkillChange[] = chosen.map((row) => ({
      mode: 'A',
      employeeId: row.candidate.employeeId,
      skillCode: this.skill(),
      proficiency: Number(this.proficiency()),
      startDate: toApiDate(row.startDate),
      endDate: toApiDate(row.endDate),
    }));
    this.saving.set(true);
    this.api
      .save({ changes })
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.toasts.success(SAVED_MESSAGE);
          this.dialogRef.close({ kind: 'saved', added: result.added });
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          const messages = Object.values(problem.errors ?? {}).flat();
          this.error.set(messages.length ? messages.join(' ') : problem.status === 409 ? ALREADY_ADDED_MESSAGE : problemMessage(problem, 'The skills could not be saved.'));
        },
      });
  }

  private update(index: number, change: Partial<CandidateRow>): void {
    this.rows.update((rows) => rows.map((row, i) => (i === index ? { ...row, ...change } : row)));
  }
}
