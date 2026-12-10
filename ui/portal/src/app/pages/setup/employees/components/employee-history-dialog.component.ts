import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { formatShortDate } from '../rules/employee-form.rules';
import { EmployeesApiService } from '../services/employees-api.service';
import { EmployeeHistoryEntry, EmployeeTabDialogData } from '../models/employees.models';

export interface EmployeeHistoryColumn {
  key: keyof EmployeeHistoryEntry;
  label: string;
  kind?: 'date' | 'dateTime';
}

/** The columns of the legacy View Employee History grid (ViewEmployeeHistory.cs), in its order and with its captions. */
export const HISTORY_COLUMNS: readonly EmployeeHistoryColumn[] = [
  { key: 'employeeId', label: 'Employee Id' },
  { key: 'oldEmployeeType', label: 'Old Employee Type' },
  { key: 'newEmployeeType', label: 'New Employee Type' },
  { key: 'reason', label: 'Reason for Change' },
  { key: 'oldHireDate', label: 'Old Hire Dt', kind: 'date' },
  { key: 'newHireDate', label: 'New Hire Dt', kind: 'date' },
  { key: 'oldTermDate', label: 'Old Term Dt', kind: 'date' },
  { key: 'newTermDate', label: 'New Term Dt', kind: 'date' },
  { key: 'oldConsultantIndicator', label: 'Old Consultant Ind' },
  { key: 'newConsultantIndicator', label: 'New Consultant Ind' },
  { key: 'lastUpdateUserName', label: 'Last Update By' },
  { key: 'lastUpdateDate', label: 'Last Update Dt', kind: 'dateTime' },
  { key: 'comments', label: 'Comments' },
  { key: 'oldEmploymentType', label: 'Old Employment Type' },
  { key: 'newEmploymentType', label: 'New Employment Type' },
  { key: 'oldActiveIndicator', label: 'Old Active Ind' },
  { key: 'newActiveIndicator', label: 'New Active Ind' },
];

/** The text of one history cell. */
export function historyCell(row: EmployeeHistoryEntry, column: EmployeeHistoryColumn): string {
  const value = row[column.key];
  if (value === null || value === undefined) return '';
  if (column.kind === 'date') return formatShortDate(String(value));
  if (column.kind === 'dateTime') return formatLegacyDateTime(String(value));
  return String(value);
}

/**
 * Legacy View Employee History (btnViewHistory, ViewEmployeeHistory.cs, Employee_GetHistory.sql): the emp_chg rows
 * written when the employee type, dates, consultant, active or employment type changed with a reason code. Read-only.
 */
@Component({
  selector: 'app-employee-history-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './employee-history-dialog.component.html',
})
export class EmployeeHistoryDialogComponent implements OnInit {
  private readonly api = inject(EmployeesApiService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  readonly data = inject<EmployeeTabDialogData>(DIALOG_DATA);

  readonly title = `View Employee History: ${this.data.name}`;
  readonly columns = HISTORY_COLUMNS;
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly rows = signal<EmployeeHistoryEntry[]>([]);

  ngOnInit(): void {
    this.api
      .history(this.data.employeeId)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (rows) => this.rows.set(rows),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The employee history could not be loaded.')),
      });
  }

  cell(row: EmployeeHistoryEntry, column: EmployeeHistoryColumn): string {
    return historyCell(row, column);
  }

  rowKey(row: EmployeeHistoryEntry, index: number): string {
    return `${row.lastChangedDate}|${row.lastUpdateDate}|${index}`;
  }
}
