import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatShortDate } from '../rules/employee-form.rules';
import { EmployeesApiService } from '../services/employees-api.service';
import { EmployeeListItem } from '../models/employees.models';

export interface EmployeeSameNameDialogData {
  lastName: string;
  firstName: string;
  /** The API message (legacy 10006); null shows the default text. */
  message: string | null;
}

/** open: show the selected existing employee instead of the new one; save: save the new employee anyway. */
export type EmployeeSameNameDialogResult = { action: 'open'; employeeId: number } | { action: 'save' };

/** Legacy 10006. */
export const SAME_NAME_MESSAGE =
  'An employee with the same first and last name exists. Check the existing employees before you save this one.';
/** Legacy 10007: opening an existing employee drops what was typed for the new one. */
export const OPEN_EXISTING_HINT = 'Opening an existing employee discards the new employee you entered.';
/** The legacy SelectEmployee shows every match; 50 is more than any name has today. */
export const SAME_NAME_PAGE_SIZE = 50;

/**
 * Legacy ValidateEmployee for a new employee whose name exists (message 10006 Yes/No/Cancel and the SelectEmployee
 * popup): the employees with exactly that name, to open one of them instead (10007), or to save the new one anyway.
 */
@Component({
  selector: 'app-employee-same-name-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './employee-same-name-dialog.component.html',
})
export class EmployeeSameNameDialogComponent implements OnInit {
  private readonly api = inject(EmployeesApiService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<EmployeeSameNameDialogResult>>(DialogRef);
  readonly data = inject<EmployeeSameNameDialogData>(DIALOG_DATA);

  readonly message = this.data.message || SAME_NAME_MESSAGE;
  readonly hint = OPEN_EXISTING_HINT;
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly matches = signal<EmployeeListItem[]>([]);
  readonly selected = signal<number | null>(null);

  ngOnInit(): void {
    // Legacy GetEmployeeSearchTable(null, last name, first name, null): the names start with the text, so keep exact matches.
    this.api
      .list({ page: 1, pageSize: SAME_NAME_PAGE_SIZE, lastName: this.data.lastName, firstName: this.data.firstName })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (page) => {
          const exact = page.items.filter((item) => this.sameName(item));
          const rows = exact.length ? exact : page.items;
          this.matches.set(rows);
          if (rows.length === 1) this.selected.set(rows[0].employeeId);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The employees with this name could not be loaded.')),
      });
  }

  day(value: string | null | undefined): string {
    return formatShortDate(value);
  }

  isActive(row: EmployeeListItem): boolean {
    return (row.activeIndicator ?? '').trim().toUpperCase() !== 'N';
  }

  select(employeeId: number): void {
    this.selected.set(employeeId);
  }

  open(): void {
    const employeeId = this.selected();
    if (employeeId !== null) this.dialogRef.close({ action: 'open', employeeId });
  }

  saveAnyway(): void {
    this.dialogRef.close({ action: 'save' });
  }

  cancel(): void {
    this.dialogRef.close();
  }

  private sameName(row: EmployeeListItem): boolean {
    const norm = (value: string | null | undefined): string => (value ?? '').trim().toUpperCase();
    return norm(row.lastName) === norm(this.data.lastName) && norm(row.firstName) === norm(this.data.firstName);
  }
}
