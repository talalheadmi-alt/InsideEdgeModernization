import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap, Params, Router } from '@angular/router';
import { Subject, catchError, combineLatest, debounceTime, filter, finalize, map, of, startWith, switchMap } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { PagedResult } from '../../../../core/setup/setup.models';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableColumn, DataTableComponent, DataTableSort } from '../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { PaginationComponent } from '../../../../shared/components/ui/pagination/pagination.component';
import { RowActionItem, RowActionsMenuComponent } from '../../../../shared/components/ui/row-actions-menu/row-actions-menu.component';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SwitchComponent } from '../../../../shared/components/ui/switch/switch.component';
import { DEFAULT_PAGE_SIZE, PAGE_SIZE_OPTIONS } from '../../state/setup-list-state';
import { EmployeeCreditCardsDialogComponent } from './employee-credit-cards-dialog.component';
import { EMPLOYEE_ID_MESSAGE, SEARCH_MAX_LENGTH, employeeLabel } from '../rules/employee-form.rules';
import { EmployeeDialogMode, EmployeeFormDialogComponent, EmployeeFormDialogData, EmployeeFormDialogResult } from './employee-form-dialog.component';
import { EmployeeHistoryDialogComponent } from './employee-history-dialog.component';
import { EmployeePhoneNumbersDialogComponent } from './employee-phone-numbers-dialog.component';
import { EmployeeSkillCodesDialogComponent } from './employee-skill-codes-dialog.component';
import { EmployeesApiService } from '../services/employees-api.service';
import {
  EMPLOYEE_MENU,
  EMPLOYEE_SEARCH_BY,
  EMPLOYEE_SORT_KEYS,
  EmployeeListItem,
  EmployeeListQuery,
  EmployeeSearchBy,
  EmployeeTabDialogData,
} from '../models/employees.models';

/** What the list shows, kept in the page URL (?by=lastName&q=smi&active=1&sort=-hireDate&page=2&size=50). */
export interface EmployeeListState {
  page: number;
  pageSize: number;
  searchBy: EmployeeSearchBy;
  search: string;
  sortBy: string | null;
  desc: boolean;
  activeOnly: boolean;
}

export const EMPLOYEE_COLUMNS: DataTableColumn[] = [
  { key: 'employeeId', label: 'Employee ID', kind: 'integer', sortable: true },
  { key: 'lastName', label: 'Last Name', sortable: true },
  { key: 'firstName', label: 'First Name', sortable: true },
  { key: 'employeeTypeDescription', label: 'Employee Type', sortable: true },
  { key: 'employmentTypeDescription', label: 'Employment Type', sortable: true },
  { key: 'departmentDescription', label: 'Department', sortable: true },
  { key: 'titleDescription', label: 'Title', sortable: true },
  { key: 'officeDescription', label: 'Office', sortable: true },
  { key: 'city', label: 'City', sortable: true },
  { key: 'state', label: 'State', sortable: true },
  { key: 'lanId', label: 'LAN ID', sortable: true },
  { key: 'email', label: 'Email Address', sortable: true },
  { key: 'activeIndicator', label: 'Active?', kind: 'flag', sortable: true },
  { key: 'hireDate', label: 'Hire Date', kind: 'date', sortable: true },
  { key: 'termDate', label: 'Term Date', kind: 'date', sortable: true },
  { key: 'reportsToName', label: 'Reports To' },
];

const SEARCH_BY_VALUES = EMPLOYEE_SEARCH_BY.map((option) => option.value) as readonly string[];

export function readEmployeeListState(params: ParamMap): EmployeeListState {
  const page = Number(params.get('page'));
  const size = Number(params.get('size'));
  const sort = params.get('sort') ?? '';
  const desc = sort.startsWith('-');
  const sortName = desc ? sort.substring(1) : sort;
  const sortable = (EMPLOYEE_SORT_KEYS as readonly string[]).includes(sortName);
  const by = params.get('by') ?? '';
  return {
    page: Number.isInteger(page) && page > 0 ? page : 1,
    pageSize: PAGE_SIZE_OPTIONS.includes(size) ? size : DEFAULT_PAGE_SIZE,
    // Legacy empSearchControl: "Employee ID" is the default search.
    searchBy: (SEARCH_BY_VALUES.includes(by) ? by : 'employeeId') as EmployeeSearchBy,
    search: (params.get('q') ?? '').trim().slice(0, SEARCH_MAX_LENGTH),
    sortBy: sortable ? sortName : null,
    desc: sortable && desc,
    activeOnly: params.get('active') === '1',
  };
}

export function toEmployeeQueryParams(state: EmployeeListState): Params {
  return {
    page: state.page > 1 ? state.page : null,
    size: state.pageSize !== DEFAULT_PAGE_SIZE ? state.pageSize : null,
    by: state.searchBy !== 'employeeId' ? state.searchBy : null,
    q: state.search || null,
    sort: state.sortBy ? (state.desc ? '-' : '') + state.sortBy : null,
    active: state.activeOnly ? '1' : null,
  };
}

/** The search of the state as the API query; null when an Employee ID search is not a number (legacy 814). */
export function toEmployeeListQuery(state: EmployeeListState): EmployeeListQuery | null {
  const query: EmployeeListQuery = {
    page: state.page,
    pageSize: state.pageSize,
    activeOnly: state.activeOnly || undefined,
    sortBy: state.sortBy ?? undefined,
    desc: state.sortBy ? state.desc : undefined,
  };
  const text = state.search.trim();
  if (!text) return query;
  if (state.searchBy === 'employeeId') {
    return /^\d{1,9}$/.test(text) && Number(text) > 0 ? { ...query, employeeId: Number(text) } : null;
  }
  if (state.searchBy === 'firstName') return { ...query, firstName: text };
  if (state.searchBy === 'lanId') return { ...query, lanId: text };
  return { ...query, lastName: text };
}

type ListResult = { ok: true; page: PagedResult<EmployeeListItem> } | { ok: false; message: string };

/**
 * Maintain > Employees (legacy menu "Employee", form EmployeeProfile): the paged employee search with the legacy
 * "Search by" choices, add/edit, the Phone Numbers, Skill Codes and Credit Cards tabs, View History and the temporary
 * password. Read-only without Update. No delete: an employee is deactivated with Active? unchecked.
 */
@Component({
  selector: 'app-employees-list',
  imports: [
    AlertComponent,
    ButtonComponent,
    DataTableComponent,
    InputDirective,
    PageBreadcrumbComponent,
    PaginationComponent,
    RowActionsMenuComponent,
    SelectFieldComponent,
    SwitchComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './employees-list.component.html',
})
export class EmployeesListComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(EmployeesApiService);
  private readonly dialogs = inject(DialogService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh$ = new Subject<void>();
  private readonly search$ = new Subject<string>();

  readonly title = 'Employees';
  readonly columns = EMPLOYEE_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly searchByOptions = EMPLOYEE_SEARCH_BY.map((option) => ({ value: option.value, label: option.label }));
  readonly searchMaxLength = SEARCH_MAX_LENGTH;
  readonly state = signal<EmployeeListState>(readEmployeeListState(this.route.snapshot.queryParamMap));
  readonly result = signal<PagedResult<EmployeeListItem> | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly searchError = signal<string | null>(null);
  readonly searchText = signal(this.state().search);
  readonly canUpdate = signal(false);
  readonly busy = signal(false);
  readonly rows = computed(() => (this.result()?.items ?? []) as unknown as Record<string, unknown>[]);
  readonly sort = computed<DataTableSort | null>(() => {
    const state = this.state();
    return state.sortBy ? { key: state.sortBy, direction: state.desc ? 'desc' : 'asc' } : null;
  });
  readonly searchPlaceholder = computed(() => EMPLOYEE_SEARCH_BY.find((option) => option.value === this.state().searchBy)?.label ?? 'Search');
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('employees'));
  readonly rowKey = (row: Record<string, unknown>): string => String(row['employeeId']);
  readonly rowClass = (row: Record<string, unknown>): string => (row['activeIndicator'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(EMPLOYEE_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));

    combineLatest([this.route.queryParamMap, this.refresh$.pipe(startWith(undefined))])
      .pipe(
        map(([params]) => readEmployeeListState(params)),
        switchMap((state) => {
          this.state.set(state);
          this.searchText.set(state.search);
          this.error.set(null);
          const query = toEmployeeListQuery(state);
          if (!query) {
            this.searchError.set(EMPLOYEE_ID_MESSAGE);
            return of<ListResult>({ ok: true, page: { items: [], page: 1, pageSize: state.pageSize, totalCount: 0, totalPages: 0 } });
          }
          this.searchError.set(null);
          this.loading.set(true);
          return this.api.list(query).pipe(
            map((page): ListResult => ({ ok: true, page })),
            catchError((error: unknown) => {
              const problem = toApiProblem(error);
              const message =
                problem.status === 0 || problem.status >= 500 || problem.status === 403
                  ? 'The employees could not be loaded.'
                  : problemMessage(problem, 'The employees could not be loaded.');
              return of<ListResult>({ ok: false, message });
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        this.loading.set(false);
        if (result.ok) this.result.set(result.page);
        else this.error.set(result.message);
      });

    this.search$
      .pipe(
        debounceTime(400),
        map((text) => text.trim()),
        filter((text) => text !== this.state().search),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((search) => this.updateState({ search, page: 1 }));
  }

  onSearch(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.searchText.set(text);
    this.search$.next(text);
  }

  /** Legacy SearchComboChanged: a new "Search by" clears the text. */
  onSearchByChange(value: string): void {
    if (value === this.state().searchBy || !SEARCH_BY_VALUES.includes(value)) return;
    this.searchText.set('');
    this.updateState({ searchBy: value as EmployeeSearchBy, search: '', page: 1 });
  }

  onSortChange(sort: DataTableSort | null): void {
    this.updateState({ sortBy: sort?.key ?? null, desc: sort?.direction === 'desc', page: 1 });
  }

  onPageChange(page: number): void {
    this.updateState({ page });
  }

  onPageSizeChange(pageSize: number): void {
    this.updateState({ pageSize, page: 1 });
  }

  onActiveOnlyChange(activeOnly: boolean): void {
    this.updateState({ activeOnly, page: 1 });
  }

  refresh(): void {
    this.refresh$.next();
  }

  /** Legacy buttons and tabs of the form: open, the three tabs, View History and (with Update) the temporary password. */
  actionsFor(): RowActionItem[] {
    const update = this.canUpdate();
    const items: RowActionItem[] = [
      { id: 'open', label: update ? 'Edit' : 'View', icon: update ? 'edit' : 'view', testId: 'row-open' },
      { id: 'phones', label: 'Phone Numbers', icon: 'view', testId: 'row-phones' },
      { id: 'skills', label: 'Skill Codes', icon: 'view', testId: 'row-skills' },
      { id: 'cards', label: 'Credit Cards', icon: 'view', testId: 'row-cards' },
      { id: 'history', label: 'View History', icon: 'view', testId: 'row-history' },
    ];
    if (update) items.push({ id: 'password', label: 'Reset Password', icon: 'edit', testId: 'row-password' });
    return items;
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    const employee = row as unknown as EmployeeListItem;
    const data: EmployeeTabDialogData = { employeeId: employee.employeeId, name: employeeLabel(employee), canUpdate: this.canUpdate() };
    switch (id) {
      case 'open':
        this.openForm(this.canUpdate() ? 'edit' : 'view', employee.employeeId);
        break;
      case 'phones':
        this.dialogs.open<void, EmployeeTabDialogData>(EmployeePhoneNumbersDialogComponent, { data, size: 'xl', ariaLabel: 'Phone Numbers' });
        break;
      case 'skills':
        this.dialogs.open<void, EmployeeTabDialogData>(EmployeeSkillCodesDialogComponent, { data, size: 'lg', ariaLabel: 'Skill Codes' });
        break;
      case 'cards':
        this.dialogs.open<void, EmployeeTabDialogData>(EmployeeCreditCardsDialogComponent, { data, size: 'lg', ariaLabel: 'Credit Cards' });
        break;
      case 'history':
        this.dialogs.open<void, EmployeeTabDialogData>(EmployeeHistoryDialogComponent, { data, size: 'xl', ariaLabel: 'View Employee History' });
        break;
      case 'password':
        this.resetPassword(employee);
        break;
    }
  }

  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  /** A temporary password by e-mail (the portal's forgot-password path); only an active employee with an e-mail address. */
  resetPassword(employee: EmployeeListItem): void {
    if (!this.canUpdate() || this.busy()) return;
    this.confirmations
      .confirm({
        title: 'Reset password?',
        message: `Email a new temporary password to ${employeeLabel(employee)}? The current temporary password stops working.`,
        confirmLabel: 'Reset Password',
      })
      .pipe(
        filter(Boolean),
        switchMap(() => {
          this.busy.set(true);
          return this.api.resetPassword(employee.employeeId).pipe(finalize(() => this.busy.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => this.toasts.success(`A temporary password was emailed to ${result.emailAddress}.`),
        error: (error: unknown) => this.toasts.error(problemMessage(toApiProblem(error), 'The password could not be reset. Try again.')),
      });
  }

  private openForm(mode: EmployeeDialogMode, employeeId?: number): void {
    this.dialogs
      .open<EmployeeFormDialogResult, EmployeeFormDialogData>(EmployeeFormDialogComponent, {
        data: { mode, employeeId, canUpdate: this.canUpdate() },
        size: 'xl',
        ariaLabel: mode === 'create' ? 'New Employee' : mode === 'edit' ? 'Edit Employee' : 'View Employee',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (!result) return;
        this.refresh();
        // Legacy SaveEmployee: a new employee stays on the screen so its tabs can be filled in; the same-name popup can
        // open the existing employee instead.
        if (result.kind === 'created' || result.kind === 'open') {
          this.openForm(this.canUpdate() ? 'edit' : 'view', result.employeeId);
        }
      });
  }

  private updateState(change: Partial<EmployeeListState>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toEmployeeQueryParams({ ...this.state(), ...change }),
      replaceUrl: change.search !== undefined && change.search !== this.state().search,
    });
  }
}
