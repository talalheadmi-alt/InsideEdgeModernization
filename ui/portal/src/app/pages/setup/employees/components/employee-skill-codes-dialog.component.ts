import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, filter, finalize, forkJoin } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { CONFIRM_DELETE_MESSAGE } from '../../employee-phone-numbers/rules/employee-phone-numbers.rules';
import { proficiencyText } from '../../employee-skill-assignment/rules/employee-skill-assignment.rules';
import { same } from '../rules/employee-form.rules';
import { EmployeesApiService } from '../services/employees-api.service';
import { EmployeeSkill, EmployeeSkillOption, EmployeeTabDialogData, SkillProficiencyOption } from '../models/employees.models';

/** The legacy default proficiency of a picked skill ("1.0"). */
export const DEFAULT_PROFICIENCY = 1;
/** Legacy 811 (DUPLICATE_RECORD: Skills). */
export function duplicateSkillMessage(code: string): string {
  return `The employee already has skill ${code}.`;
}
export const SKILL_REQUIRED_MESSAGE = 'Skill Code is required.';
const CONFLICT_MESSAGE = 'The skill was changed by another user. The list was reloaded.';

type Option = { value: string; label: string };

/**
 * The Skill Codes tab of the Employee form (legacy dgdEmpSkills, usp_employee_i_u_emp_skills): Skill Code, Skill
 * Description and Proficiency. A new skill is an active skill the employee does not have yet, with proficiency 1.0 by
 * default; a row can change its skill code (the legacy grid lets it be edited) and its proficiency; each add, change and
 * delete is saved at once with the row version read. Read-only without Update.
 */
@Component({
  selector: 'app-employee-skill-codes-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './employee-skill-codes-dialog.component.html',
})
export class EmployeeSkillCodesDialogComponent implements OnInit {
  private readonly api = inject(EmployeesApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  readonly data = inject<EmployeeTabDialogData>(DIALOG_DATA);

  readonly title = `Skill Codes: ${this.data.name}`;
  readonly canUpdate = this.data.canUpdate;
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly addError = signal<string | null>(null);
  readonly rows = signal<EmployeeSkill[]>([]);
  readonly skills = signal<EmployeeSkillOption[]>([]);
  readonly proficiencies = signal<SkillProficiencyOption[]>([]);
  readonly addSkill = signal('');
  readonly addProficiency = signal(proficiencyText(DEFAULT_PROFICIENCY));
  /** The skill code of the row being changed. */
  readonly editing = signal<string | null>(null);
  readonly editSkill = signal('');
  readonly editProficiency = signal('');

  readonly proficiencyOptions = computed<Option[]>(() => this.proficiencies().map((p) => ({ value: proficiencyText(p.value), label: p.label })));
  /** Active skills the employee does not have yet (legacy GetAllActiveSkills and the 811 check). */
  readonly addOptions = computed<Option[]>(() => this.choices(null));

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    forkJoin({
      rows: this.api.skillsOf(this.data.employeeId),
      skills: this.api.skills(),
      proficiencies: this.api.proficiencies(),
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ rows, skills, proficiencies }) => {
          this.rows.set(rows);
          this.skills.set(skills);
          this.proficiencies.set(proficiencies);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The skills could not be loaded.')),
      });
  }

  /** The skills a row can change to: active skills not assigned to another row, plus its own. */
  editOptions(row: EmployeeSkill): Option[] {
    return this.choices(row);
  }

  proficiency(row: EmployeeSkill): string {
    return proficiencyText(row.proficiency);
  }

  /** Legacy dgdEmpSkills_SelectedIndexChanged: picking a skill sets the proficiency to 1.0. */
  pickAddSkill(code: string): void {
    this.addSkill.set(code);
    this.addProficiency.set(proficiencyText(DEFAULT_PROFICIENCY));
    this.addError.set(null);
  }

  pickAddProficiency(value: string): void {
    this.addProficiency.set(value);
  }

  add(): void {
    if (!this.canUpdate || this.busy()) return;
    const code = this.addSkill().trim();
    if (!code) {
      this.addError.set(SKILL_REQUIRED_MESSAGE);
      return;
    }
    if (this.rows().some((row) => same(row.skillCode, code))) {
      this.addError.set(duplicateSkillMessage(code));
      return;
    }
    this.addError.set(null);
    this.run(this.api.addSkill(this.data.employeeId, { skillCode: code, proficiency: Number(this.addProficiency()) }), 'The skill was added.', () => {
      this.addSkill.set('');
      this.addProficiency.set(proficiencyText(DEFAULT_PROFICIENCY));
    });
  }

  startEdit(row: EmployeeSkill): void {
    if (!this.canUpdate || this.busy()) return;
    this.editing.set(row.skillCode.trim());
    this.editSkill.set(row.skillCode.trim());
    this.editProficiency.set(proficiencyText(row.proficiency));
  }

  pickEditSkill(code: string): void {
    // Legacy: a newly picked skill starts at 1.0.
    if (!same(code, this.editSkill())) this.editProficiency.set(proficiencyText(DEFAULT_PROFICIENCY));
    this.editSkill.set(code);
  }

  pickEditProficiency(value: string): void {
    this.editProficiency.set(value);
  }

  cancelEdit(): void {
    this.editing.set(null);
  }

  saveEdit(row: EmployeeSkill): void {
    if (!this.canUpdate || this.busy()) return;
    const code = this.editSkill().trim();
    if (!code) {
      this.error.set(SKILL_REQUIRED_MESSAGE);
      return;
    }
    if (!same(code, row.skillCode) && this.rows().some((other) => same(other.skillCode, code))) {
      this.error.set(duplicateSkillMessage(code));
      return;
    }
    const request = this.api.updateSkill(this.data.employeeId, row.skillCode.trim(), {
      skillCode: code,
      proficiency: Number(this.editProficiency()),
      rowVersion: row.rowVersion,
    });
    this.run(request, 'Successfully saved changes.', () => this.editing.set(null));
  }

  remove(row: EmployeeSkill): void {
    if (!this.canUpdate || this.busy()) return;
    this.confirmations
      .confirm({ title: 'Delete skill?', message: CONFIRM_DELETE_MESSAGE, confirmLabel: 'Delete', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.run(this.api.removeSkill(this.data.employeeId, row.skillCode.trim(), row.rowVersion), 'The skill was deleted.'));
  }

  private run(request: Observable<unknown>, success: string, done?: () => void): void {
    this.busy.set(true);
    this.error.set(null);
    request
      .pipe(
        finalize(() => this.busy.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          done?.();
          this.toasts.success(success);
          this.load();
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.code === ProblemCodes.concurrencyConflict || problem.status === 404) {
            this.editing.set(null);
            this.load();
            this.error.set(CONFLICT_MESSAGE);
            return;
          }
          const messages = problem.code === ProblemCodes.validationFailed ? Object.values(problem.errors ?? {}).flat() : [];
          this.error.set(messages.length ? messages.join(' ') : problemMessage(problem, 'The skill could not be saved.'));
        },
      });
  }

  private choices(row: EmployeeSkill | null): Option[] {
    const taken = this.rows()
      .filter((other) => !row || !same(other.skillCode, row.skillCode))
      .map((other) => other.skillCode.trim().toUpperCase());
    const list = this.skills()
      .filter((skill) => same(skill.activeIndicator, 'Y') && !taken.includes(skill.code.trim().toUpperCase()))
      .map((skill) => ({ value: skill.code.trim(), label: `${skill.code.trim()} - ${skill.description}` }));
    if (row && !list.some((option) => same(option.value, row.skillCode))) {
      list.unshift({ value: row.skillCode.trim(), label: `${row.skillCode.trim()} - ${row.skillDescription}` });
    }
    return list;
  }
}
