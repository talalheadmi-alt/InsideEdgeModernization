import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, debounceTime, distinctUntilChanged, finalize, map, of, switchMap } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { PaginationComponent } from '../../../../shared/components/ui/pagination/pagination.component';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { PAGE_SIZE_OPTIONS } from '../../state/setup-list-state';
import { EmployeeLoginActivityApiService } from '../services/employee-login-activity-api.service';
import {
  ActivityEmployeeMode,
  ActivityScreenMode,
  ActivityTypeLookup,
  EMPLOYEE_LOGIN_ACTIVITY_MENU,
  EmployeeSearchResult,
  LoginActivityEmployee,
  PagedLoginActivity,
} from '../models/employee-login-activity.models';
import { ResetPasswordDialogComponent, ResetPasswordDialogData, ResetPasswordDialogResult } from './reset-password-dialog.component';

/** Legacy message 814. */
export const ENTER_EMPLOYEE_ID_MESSAGE = 'Please enter a valid Employee Id.';
/** Legacy message 55506. */
export const INVALID_START_DATE_MESSAGE = 'Invalid Start Date';
/** Legacy message 55507. */
export const INVALID_END_DATE_MESSAGE = 'Invalid End Date';
/** Legacy message 5017. */
export const START_AFTER_END_MESSAGE = 'Start Date cannot be greater than End Date.';
/** The search of all employees defaults to the last 30 days (the table has hundreds of thousands of rows). */
export const DEFAULT_DAYS = 30;

export const ACTIVITY_COLUMNS: DataTableColumn[] = [
  { key: 'employeeName', label: 'Employee Name' },
  { key: 'employeeId', label: 'Emp ID', kind: 'integer' },
  { key: 'activityDate', label: 'Activity Date', kind: 'dateTime' },
  { key: 'ipAddress', label: 'IP Address' },
  { key: 'activity', label: 'Activity' },
  { key: 'activityError', label: 'Activity Error' },
  { key: 'lastUpdateUserName', label: 'Last Updated Username' },
  { key: 'lastUpdateUserId', label: 'Last Updated UserId', kind: 'integer' },
  { key: 'lastUpdateDate', label: 'Last Updated Date', kind: 'dateTime' },
];

const PAGE_SIZE = 50;

/** "2026-12-31" in the local time zone. */
export function isoDay(date: Date): string {
  const pad = (n: number): string => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/** The default range: the last 30 days up to today. */
export function defaultRange(today = new Date()): { start: string; end: string } {
  const start = new Date(today.getFullYear(), today.getMonth(), today.getDate() - (DEFAULT_DAYS - 1));
  return { start: isoDay(start), end: isoDay(today) };
}

/**
 * Maintain > System > Security > Employee Login Activity (legacy EmpLoginActivity). Two modes like the legacy radio
 * buttons: "Search" lists the login activity (paged on the server) by employee, activity type and date range, and
 * "Reset Password" finds an employee and emails it a temporary password after a confirmation. Resetting needs the Update
 * permission.
 */
@Component({
  selector: 'app-employee-login-activity-list',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, PaginationComponent, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './employee-login-activity-list.component.html',
})
export class EmployeeLoginActivityListComponent {
  private readonly api = inject(EmployeeLoginActivityApiService);
  private readonly dialogs = inject(DialogService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly lastName$ = new Subject<string>();

  readonly title = 'Employee Login Activity';
  readonly columns = ACTIVITY_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;

  readonly screenMode = signal<ActivityScreenMode>('search');
  readonly employeeMode = signal<ActivityEmployeeMode>('all');
  readonly employeeIdText = signal('');
  readonly lastNameText = signal('');
  readonly matches = signal<EmployeeSearchResult[]>([]);
  readonly activityType = signal('ALL');
  readonly startDate = signal(defaultRange().start);
  readonly endDate = signal(defaultRange().end);
  readonly activityTypes = signal<ActivityTypeLookup[]>([]);

  readonly result = signal<PagedLoginActivity | null>(null);
  readonly employee = signal<LoginActivityEmployee | null>(null);
  readonly retrieved = signal(false);
  readonly pageSize = signal(PAGE_SIZE);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);
  /** The message of the last password reset (never has the password). */
  readonly resetNotice = signal<string | null>(null);

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('employee-login-activity'));
  readonly rows = computed(() => (this.result()?.items ?? []) as unknown as Record<string, unknown>[]);
  readonly employeeRows = computed(() => (this.employee() ? [this.employee()] : []) as unknown as Record<string, unknown>[]);
  readonly employeeColumns: DataTableColumn[] = [
    { key: 'employeeName', label: 'Employee Name' },
    { key: 'employeeId', label: 'Emp ID', kind: 'integer' },
    { key: 'emailAddress', label: 'Email Address' },
    { key: 'activeIndicator', label: 'Active', kind: 'flag' },
    { key: 'lastUpdateDate', label: 'Last Update Date', kind: 'dateTime' },
    { key: 'lastUpdateUserId', label: 'Last Update Userid', kind: 'integer' },
  ];
  readonly employeeModeOptions = computed(() => {
    const options = [
      { value: 'all', label: 'All Employees' },
      { value: 'id', label: 'Employee ID' },
      { value: 'lastName', label: 'Employee Last Name' },
    ];
    // Legacy: resetting a password needs one employee.
    return this.screenMode() === 'reset' ? options.slice(1) : options;
  });
  readonly activityTypeOptions = computed(() => this.activityTypes().map((t) => ({ value: t.code, label: t.description })));
  readonly matchOptions = computed(() =>
    this.matches().map((m) => ({ value: String(m.employeeId), label: `${m.lastName}, ${m.firstName} (${m.employeeId})${m.employeeTypeDescription ? ' - ' + m.employeeTypeDescription : ''}` })),
  );
  readonly rowKey = (row: Record<string, unknown>): string => `${row['activityId']}|${row['activity']}`;
  readonly employeeKey = (row: Record<string, unknown>): string => String(row['employeeId']);

  constructor() {
    this.permissions
      .levelOf(EMPLOYEE_LOGIN_ACTIVITY_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));

    this.api.activityTypes().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (types) => this.activityTypes.set(types), error: () => undefined });

    this.lastName$
      .pipe(
        debounceTime(300),
        map((text) => text.trim()),
        distinctUntilChanged(),
        switchMap((text) => (text ? this.api.searchEmployees(text).pipe(catchError(() => of<EmployeeSearchResult[]>([]))) : of<EmployeeSearchResult[]>([]))),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((matches) => this.matches.set(matches));
  }

  /** The legacy Search / Reset Password radio buttons. */
  setScreenMode(mode: ActivityScreenMode): void {
    if (mode === 'reset' && !this.canUpdate()) return;
    this.screenMode.set(mode);
    this.clearEmployeeSearch(mode === 'reset' ? 'id' : 'all');
    this.activityType.set('ALL');
    this.resetDates();
    this.clearResults();
    this.error.set(null);
  }

  setEmployeeMode(mode: string): void {
    if (mode !== 'all' && mode !== 'id' && mode !== 'lastName') return;
    this.clearEmployeeSearch(mode);
    this.clearResults();
    this.error.set(null);
  }

  onEmployeeIdInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const digits = input.value.replace(/\D/g, '').slice(0, 9);
    if (digits !== input.value) input.value = digits;
    this.employeeIdText.set(digits);
    this.clearResults();
  }

  onLastNameInput(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.lastNameText.set(text);
    this.employeeIdText.set('');
    this.clearResults();
    this.lastName$.next(text);
  }

  /** Legacy: picking a last name switches to "Employee ID" with the id filled in. */
  pickMatch(employeeId: string): void {
    this.employeeIdText.set(employeeId);
    this.employeeMode.set('id');
    this.matches.set([]);
    this.lastNameText.set('');
  }

  setActivityType(code: string): void {
    this.activityType.set(code);
    this.clearResults();
  }

  onDateInput(field: 'startDate' | 'endDate', event: Event): void {
    this[field].set((event.target as HTMLInputElement).value);
    this.clearResults();
  }

  /** Legacy Retrieve. */
  retrieve(page = 1): void {
    const employeeId = Number(this.employeeIdText());
    const needsEmployee = this.screenMode() === 'reset' || this.employeeMode() !== 'all';
    if (needsEmployee && !(Number.isInteger(employeeId) && employeeId > 0)) {
      this.error.set(ENTER_EMPLOYEE_ID_MESSAGE);
      return;
    }
    this.resetNotice.set(null);
    if (this.screenMode() === 'reset') {
      this.retrieveEmployee(employeeId);
      return;
    }

    const start = this.startDate().trim();
    const end = this.endDate().trim();
    const dateError = !start && end ? INVALID_START_DATE_MESSAGE : start && !end ? INVALID_END_DATE_MESSAGE : start && end && start > end ? START_AFTER_END_MESSAGE : null;
    if (dateError) {
      this.error.set(dateError);
      return;
    }
    this.error.set(null);
    this.loading.set(true);
    this.api
      .search({
        page,
        pageSize: this.pageSize(),
        employeeId: needsEmployee ? employeeId : undefined,
        activityType: this.activityType(),
        startDate: start || undefined,
        endDate: end || undefined,
      })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.result.set(result);
          this.retrieved.set(true);
        },
        error: (error: unknown) => this.error.set(this.messageOf(error, 'The login activity could not be loaded.')),
      });
  }

  /** Legacy Reset: back to the Search mode with the defaults. */
  reset(): void {
    this.screenMode.set('search');
    this.clearEmployeeSearch('all');
    this.activityType.set('ALL');
    this.resetDates();
    this.clearResults();
    this.error.set(null);
    this.resetNotice.set(null);
  }

  onPageChange(page: number): void {
    this.retrieve(page);
  }

  onPageSizeChange(pageSize: number): void {
    this.pageSize.set(pageSize);
    this.retrieve(1);
  }

  /** Legacy "Reset PW" button: confirm, then set and mail a temporary password. */
  resetPassword(): void {
    const employee = this.employee();
    if (!employee || !this.canUpdate()) return;
    this.dialogs
      .open<ResetPasswordDialogResult, ResetPasswordDialogData>(ResetPasswordDialogComponent, {
        data: { employee },
        size: 'md',
        role: 'alertdialog',
        ariaLabel: 'Reset Password',
        disableClose: true,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((outcome) => {
        if (outcome?.kind === 'reset') this.resetNotice.set(`Password is sent to ${outcome.result.emailAddress}.`);
      });
  }

  private retrieveEmployee(employeeId: number): void {
    this.error.set(null);
    this.loading.set(true);
    this.api
      .employee(employeeId)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (employee) => {
          this.employee.set(employee);
          this.retrieved.set(true);
        },
        error: (error: unknown) => {
          this.employee.set(null);
          this.retrieved.set(true);
          this.error.set(this.messageOf(error, 'The employee could not be loaded.'));
        },
      });
  }

  private messageOf(error: unknown, fallback: string): string {
    const problem = toApiProblem(error);
    const messages = Object.values(problem.errors ?? {}).flat();
    return messages.length ? messages.join(' ') : problemMessage(problem, fallback);
  }

  private clearEmployeeSearch(mode: ActivityEmployeeMode): void {
    this.employeeMode.set(mode);
    this.employeeIdText.set('');
    this.lastNameText.set('');
    this.matches.set([]);
  }

  private resetDates(): void {
    const range = defaultRange();
    this.startDate.set(range.start);
    this.endDate.set(range.end);
  }

  private clearResults(): void {
    this.result.set(null);
    this.employee.set(null);
    this.retrieved.set(false);
    this.resetNotice.set(null);
  }
}
