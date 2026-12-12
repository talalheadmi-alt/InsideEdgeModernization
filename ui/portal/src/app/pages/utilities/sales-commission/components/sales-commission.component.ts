import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Subject, catchError, debounceTime, distinctUntilChanged, filter, finalize, map, of, switchMap, tap } from 'rxjs';
import { AuthService } from '../../../../core/auth/auth.service';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { utilityErrorText } from '../../utility-errors';
import { CommissionEmployee, CommissionEmployeeMatch, CommissionEmployeeMode, CommissionRow, SALES_COMMISSION_MENU } from '../models/sales-commission.models';
import { SalesCommissionApiService } from '../services/sales-commission-api.service';

/** Legacy message 4501. */
export const SELECT_EMPLOYEE_MESSAGE = 'Please Select Employee.';
/** Legacy message 4502. */
export const SELECT_PERIOD_MESSAGE = 'Please select the Period Year/Month.';
/** Legacy message 4506, with the employees skipped. */
export const quotaMissing = (employeeIds: readonly number[]): string =>
  `Quota Amount may be expired or not entered for this employee: ${employeeIds.join(", ")}.`;
/** Legacy message 822. */
export const SAVED_MESSAGE = 'Successfully Saved changes.';
/** Legacy message 4500. */
export const runQuestion = (fromMonth: number, toMonth: number): string =>
  `Sales Commission will be calculated from Period Month ${fromMonth} to Period Month ${toMonth}. Are you sure you want to proceed?`;

const money = (key: string, label: string): DataTableColumn => ({ key, label, kind: 'decimal', scale: 2 });

/** The legacy "Calculated Sales Commission" grid. */
export const COMMISSION_COLUMNS: DataTableColumn[] = [
  { key: 'employeeId', label: 'Emp Id', kind: 'integer' },
  { key: 'employeeName', label: 'Emp Name' },
  { key: 'year', label: 'Year' },
  { key: 'month', label: 'Month', kind: 'integer' },
  money('productRevenue', 'Product Rev'),
  money('productQuotaValue', 'Product Quota Val'),
  money('productCost', 'Product Cost'),
  money('smartNetRevenue', 'SmartNet Rev'),
  money('smartNetCost', 'SmartNet Cost'),
  money('serviceRevenue', 'Service Rev'),
  money('contractRevenue', 'Contract Rev'),
  money('commissionEarned', 'Comm Earned'),
];

/**
 * Utilities > Calculate Sales Commission (legacy UtilSalesCommission). Pick an employee (Employee ID, Employee LName or
 * All Employees) and a period, confirm the month range (message 4500) and Run: the API calculates and saves each month,
 * then the grid shows the result. With View permission only, the screen is limited to the signed-in employee, as the
 * legacy V mode.
 */
@Component({
  selector: 'app-sales-commission',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './sales-commission.component.html',
})
export class SalesCommissionComponent {
  private readonly api = inject(SalesCommissionApiService);
  private readonly confirmDialog = inject(ConfirmDialogService);
  private readonly navigation = inject(NavigationService);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly lastName$ = new Subject<string>();

  readonly title = 'Calculate Sales Commission';
  readonly columns = COMMISSION_COLUMNS;
  readonly modeOptions = [
    { value: 'id', label: 'Employee ID' },
    { value: 'lastName', label: 'Employee LName' },
    { value: 'all', label: 'All Employees' },
  ];
  readonly monthOptions = Array.from({ length: 12 }, (_, i) => ({ value: String(i + 1), label: String(i + 1) }));

  readonly mode = signal<CommissionEmployeeMode>('id');
  readonly employeeIdText = signal('');
  readonly lastNameText = signal('');
  readonly includeInactive = signal(false);
  readonly matches = signal<CommissionEmployeeMatch[]>([]);
  readonly employee = signal<CommissionEmployee | null>(null);
  readonly yearText = signal(String(new Date().getFullYear()));
  readonly month = signal<string | undefined>(undefined);

  readonly rows = signal<CommissionRow[]>([]);
  readonly skipped = signal<number[]>([]);
  readonly running = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  /** Legacy V mode: the screen is limited to the signed-in employee. */
  readonly ownOnly = signal(true);

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('utilities/sales-commission'));
  readonly matchOptions = computed(() =>
    this.matches()
      .filter((m) => this.includeInactive() || m.activeIndicator === 'Y')
      .map((m) => ({ value: String(m.employeeId), label: `${m.lastName}, ${m.firstName} (${m.employeeId})${m.employeeTypeDescription ? ' - ' + m.employeeTypeDescription : ''}` })),
  );
  readonly tableRows = computed(() => this.rows() as unknown as Record<string, unknown>[]);
  readonly rowKey = (row: Record<string, unknown>): string => `${row['employeeId']}|${row['year']}|${row['month']}`;
  readonly quotaMissing = quotaMissing;

  constructor() {
    inject(MenuPermissionService)
      .levelOf(SALES_COMMISSION_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => {
        const own = level !== 'Update';
        this.ownOnly.set(own);
        const userId = this.auth.user()?.employeeId;
        if (own && userId) {
          this.mode.set('id');
          this.employeeIdText.set(String(userId));
          this.lookUpEmployee();
        }
      });

    this.lastName$
      .pipe(
        debounceTime(300),
        map((text) => text.trim()),
        distinctUntilChanged(),
        switchMap((text) => (text ? this.api.searchEmployees(text).pipe(catchError(() => of<CommissionEmployeeMatch[]>([]))) : of<CommissionEmployeeMatch[]>([]))),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((matches) => this.matches.set(matches));
  }

  /** Legacy SearchByComboSelectedIndexChanged. */
  setMode(mode: string): void {
    if (this.ownOnly() || (mode !== 'id' && mode !== 'lastName' && mode !== 'all')) return;
    this.mode.set(mode);
    this.employeeIdText.set('');
    this.lastNameText.set('');
    this.matches.set([]);
    this.employee.set(null);
    this.error.set(null);
    this.clearRows();
  }

  onEmployeeIdInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const digits = input.value.replace(/\D/g, '').slice(0, 9);
    if (digits !== input.value) input.value = digits;
    this.employeeIdText.set(digits);
    this.employee.set(null);
    this.clearRows();
  }

  onLastNameInput(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.lastNameText.set(text);
    this.employeeIdText.set('');
    this.employee.set(null);
    this.lastName$.next(text);
  }

  toggleInactive(event: Event): void {
    this.includeInactive.set((event.target as HTMLInputElement).checked);
  }

  /** Picking a last name fills the employee, as the legacy multi-column combo. */
  pickMatch(employeeId: string): void {
    this.employeeIdText.set(employeeId);
    this.lookUpEmployee();
  }

  /** Legacy GetEmpNameType: the name and type, or message 4515 / 4503. */
  lookUpEmployee(): void {
    const employeeId = Number(this.employeeIdText());
    if (!(employeeId > 0)) return;
    this.api
      .employee(employeeId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (employee) => {
          this.employee.set(employee);
          this.error.set(null);
        },
        error: (error: unknown) => {
          this.employee.set(null);
          this.error.set(utilityErrorText(error, 'The employee could not be loaded.'));
        },
      });
  }

  onYearInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const digits = input.value.replace(/\D/g, '').slice(0, 4);
    if (digits !== input.value) input.value = digits;
    this.yearText.set(digits);
    this.clearRows();
  }

  setMonth(month: string): void {
    this.month.set(month);
    this.clearRows();
  }

  /** Legacy Run Commission: check, confirm the month range, run, show the grid and message 822. */
  run(): void {
    const all = this.mode() === 'all';
    const employeeId = Number(this.employeeIdText());
    if (!all && !(employeeId > 0)) {
      this.error.set(SELECT_EMPLOYEE_MESSAGE);
      return;
    }
    const year = Number(this.yearText());
    const month = Number(this.month());
    if (!(year > 0) || !(month >= 1 && month <= 12)) {
      this.error.set(SELECT_PERIOD_MESSAGE);
      return;
    }
    this.error.set(null);
    this.notice.set(null);
    this.running.set(true);
    this.api
      .range(year, month)
      .pipe(
        switchMap((range) => this.confirmDialog.confirm({ title: this.title, message: runQuestion(range.fromMonth, range.toMonth), confirmLabel: 'Yes', cancelLabel: 'No' })),
        filter(Boolean),
        switchMap(() => this.api.run({ employeeId: all ? null : employeeId, year, month })),
        tap((result) => {
          this.rows.set(result.rows);
          this.skipped.set(result.skippedEmployees);
          this.notice.set(SAVED_MESSAGE);
        }),
        catchError((error: unknown) => {
          this.error.set(utilityErrorText(error, 'The sales commission could not be calculated.'));
          return EMPTY;
        }),
        finalize(() => this.running.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  /** Legacy Reset. */
  reset(): void {
    if (!this.ownOnly()) {
      this.mode.set('id');
      this.employeeIdText.set('');
      this.employee.set(null);
    }
    this.lastNameText.set('');
    this.matches.set([]);
    this.yearText.set(String(new Date().getFullYear()));
    this.month.set(undefined);
    this.error.set(null);
    this.notice.set(null);
    this.clearRows();
  }

  private clearRows(): void {
    this.rows.set([]);
    this.skipped.set([]);
  }
}
