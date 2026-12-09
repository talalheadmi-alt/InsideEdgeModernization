import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, debounceTime, distinctUntilChanged, filter, finalize, map, of, switchMap } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableCellDirective, DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { PaginationComponent } from '../../../../shared/components/ui/pagination/pagination.component';
import { RowActionItem, RowActionsMenuComponent } from '../../../../shared/components/ui/row-actions-menu/row-actions-menu.component';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { SwitchComponent } from '../../../../shared/components/ui/switch/switch.component';
import { PAGE_SIZE_OPTIONS } from '../../state/setup-list-state';
import { EmployeePhoneDialogMode, EmployeePhoneFormDialogComponent, EmployeePhoneFormDialogData, EmployeePhoneFormDialogResult } from './employee-phone-form-dialog.component';
import { EmployeePhoneNumbersApiService } from '../services/employee-phone-numbers-api.service';
import {
  CarrierLookup,
  EMPLOYEE_PHONE_MENU,
  EmployeePhone,
  EmployeePhoneEmployee,
  EmployeeSearchMode,
  EmployeeSearchResult,
  EmployeeTypeLookup,
  PagedEmployees,
  PhoneTypeLookup,
  RegionLookup,
} from '../models/employee-phone-numbers.models';
import { CONFIRM_DELETE_MESSAGE, ENTER_EMPLOYEE_ID_MESSAGE, formatPhone } from '../rules/employee-phone-numbers.rules';

/** The legacy "All" entries of the Emp Type and Zone lists. */
export const ALL_OPTION = '';

export const EMPLOYEE_COLUMNS: DataTableColumn[] = [
  { key: 'employeeId', label: 'Emp Id', kind: 'integer' },
  { key: 'lastName', label: 'Last Name' },
  { key: 'firstName', label: 'First Name' },
  { key: 'city', label: 'City' },
  { key: 'state', label: 'State' },
  { key: 'zip', label: 'Zip' },
  { key: 'country', label: 'Country' },
  { key: 'officeCode', label: 'Office' },
  { key: 'region', label: 'Zone' },
  { key: 'consultantIndicator', label: 'Consultant', kind: 'flag' },
  { key: 'employeeTypes', label: 'Type' },
  { key: 'activeIndicator', label: 'Active', kind: 'flag' },
];

export const PHONE_COLUMNS: DataTableColumn[] = [
  { key: 'typeDescription', label: 'Phone Type' },
  { key: 'number', label: 'Phone#' },
  { key: 'extension', label: 'Phone Ext' },
  { key: 'carrierName', label: 'Carrier' },
  { key: 'priority', label: 'Priority', kind: 'integer' },
];

const PAGE_SIZE = 25;

/**
 * Maintain > Employees > Employee Phone Numbers (legacy EmpPhone): search an employee (by id, by last name, or all
 * employees of a type and zone), then add, edit and delete its phone numbers. Phone numbers are shown in the phone mask
 * of the employee's country. Read-only without the Update permission.
 */
@Component({
  selector: 'app-employee-phone-numbers-list',
  imports: [
    AlertComponent,
    ButtonComponent,
    DataTableCellDirective,
    DataTableComponent,
    InputDirective,
    PageBreadcrumbComponent,
    PaginationComponent,
    RowActionsMenuComponent,
    SelectFieldComponent,
    SpinnerComponent,
    SwitchComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './employee-phone-numbers-list.component.html',
})
export class EmployeePhoneNumbersListComponent {
  private readonly api = inject(EmployeePhoneNumbersApiService);
  private readonly dialogs = inject(DialogService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly lastName$ = new Subject<string>();

  readonly title = 'Employee Phone Numbers';
  readonly employeeColumns = EMPLOYEE_COLUMNS;
  readonly phoneColumns = PHONE_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly modeOptions: { value: EmployeeSearchMode; label: string }[] = [
    { value: 'id', label: 'Employee Id' },
    { value: 'lastName', label: 'Employee Last Name' },
    { value: 'all', label: 'All Employees' },
  ];

  readonly mode = signal<EmployeeSearchMode>('id');
  readonly employeeIdText = signal('');
  readonly lastNameText = signal('');
  readonly matches = signal<EmployeeSearchResult[]>([]);
  readonly employeeType = signal(ALL_OPTION);
  readonly region = signal(ALL_OPTION);
  readonly activeOnly = signal(false);
  readonly employeeTypes = signal<EmployeeTypeLookup[]>([]);
  readonly regions = signal<RegionLookup[]>([]);
  readonly phoneTypes = signal<PhoneTypeLookup[]>([]);
  readonly carriers = signal<CarrierLookup[]>([]);

  readonly employees = signal<PagedEmployees | null>(null);
  readonly pageSize = signal(PAGE_SIZE);
  readonly loading = signal(false);
  readonly selected = signal<EmployeePhoneEmployee | null>(null);
  readonly phones = signal<EmployeePhone[]>([]);
  readonly phonesLoading = signal(false);
  readonly error = signal<string | null>(null);
  readonly phonesError = signal<string | null>(null);
  readonly canUpdate = signal(false);

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('employee-phone-numbers'));
  readonly employeeRows = computed(() => (this.employees()?.items ?? []) as unknown as Record<string, unknown>[]);
  readonly phoneRows = computed(() => this.phones() as unknown as Record<string, unknown>[]);
  readonly employeeTypeOptions = computed(() => [{ value: ALL_OPTION, label: '<ALL>' }, ...this.employeeTypes().map((t) => ({ value: t.code, label: `${t.code} - ${t.description}` }))]);
  readonly regionOptions = computed(() => [{ value: ALL_OPTION, label: '<ALL>' }, ...this.regions().map((r) => ({ value: String(r.region), label: r.description }))]);
  readonly matchOptions = computed(() =>
    this.matches().map((m) => ({ value: String(m.employeeId), label: `${m.lastName}, ${m.firstName} (${m.employeeId})${m.employeeTypeDescription ? ' - ' + m.employeeTypeDescription : ''}` })),
  );
  readonly allMode = computed(() => this.mode() === 'all');
  readonly employeeKey = (row: Record<string, unknown>): string => String(row['employeeId']);
  readonly phoneKey = (row: Record<string, unknown>): string => String(row['phoneId']);
  readonly employeeRowClass = (row: Record<string, unknown>): string => (row['employeeId'] === this.selected()?.employeeId ? 'bg-brand-50/60 dark:bg-brand-500/10' : '');

  constructor() {
    this.permissions
      .levelOf(EMPLOYEE_PHONE_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));

    this.api.employeeTypes().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (types) => this.employeeTypes.set(types), error: () => undefined });
    this.api.regions().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (regions) => this.regions.set(regions), error: () => undefined });
    this.api.phoneTypes().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (types) => this.phoneTypes.set(types), error: () => undefined });
    this.api.carriers().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (carriers) => this.carriers.set(carriers), error: () => undefined });

    this.lastName$
      .pipe(
        debounceTime(300),
        map((text) => text.trim()),
        distinctUntilChanged(),
        switchMap((text) => (text ? this.api.searchByLastName(text).pipe(catchError(() => of<EmployeeSearchResult[]>([]))) : of<EmployeeSearchResult[]>([]))),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((matches) => this.matches.set(matches));
  }

  /** Legacy "Search by" combo: clears the previous search; All Employees starts with Only Active checked. */
  setMode(mode: string): void {
    if (mode !== 'id' && mode !== 'lastName' && mode !== 'all') return;
    this.mode.set(mode);
    this.employeeIdText.set('');
    this.lastNameText.set('');
    this.matches.set([]);
    this.employeeType.set(ALL_OPTION);
    this.region.set(ALL_OPTION);
    this.activeOnly.set(mode === 'all');
    this.clearResults();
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

  /** Legacy: picking a last name switches to "Employee Id" with the id filled in. */
  pickMatch(employeeId: string): void {
    this.employeeIdText.set(employeeId);
    this.mode.set('id');
    this.matches.set([]);
    this.lastNameText.set('');
    this.retrieve();
  }

  setEmployeeType(value: string): void {
    this.employeeType.set(value);
    this.clearResults();
  }

  setRegion(value: string): void {
    this.region.set(value);
    this.clearResults();
  }

  setActiveOnly(value: boolean): void {
    this.activeOnly.set(value);
    this.clearResults();
  }

  /** Legacy Retrieve. */
  retrieve(page = 1): void {
    const mode = this.mode();
    const employeeId = Number(this.employeeIdText());
    if (mode !== 'all' && !(Number.isInteger(employeeId) && employeeId > 0)) {
      this.error.set(ENTER_EMPLOYEE_ID_MESSAGE);
      return;
    }
    this.error.set(null);
    this.loading.set(true);
    this.api
      .employees({
        page,
        pageSize: this.pageSize(),
        employeeId: mode === 'all' ? undefined : employeeId,
        employeeType: mode === 'all' && this.employeeType() ? this.employeeType() : undefined,
        region: mode === 'all' && this.region() ? Number(this.region()) : undefined,
        activeOnly: mode === 'all' && this.activeOnly() ? true : undefined,
      })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.employees.set(result);
          this.selected.set(null);
          this.phones.set([]);
          if (mode !== 'all' && result.items.length) this.selectEmployee(result.items[0]);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The employees could not be loaded.')),
      });
  }

  /** Legacy Reset. */
  reset(): void {
    this.setMode('id');
    this.error.set(null);
  }

  onPageChange(page: number): void {
    this.retrieve(page);
  }

  onPageSizeChange(pageSize: number): void {
    this.pageSize.set(pageSize);
    this.retrieve(1);
  }

  onEmployeeAction(id: string, row: Record<string, unknown>): void {
    if (id !== 'open') return;
    const employee = this.employees()?.items.find((e) => e.employeeId === row['employeeId']);
    if (employee) this.selectEmployee(employee);
  }

  employeeActions(): RowActionItem[] {
    return [{ id: 'open', label: 'Phone numbers', icon: 'view', testId: 'employee-open' }];
  }

  selectEmployee(employee: EmployeePhoneEmployee): void {
    this.selected.set(employee);
    this.loadPhones(employee.employeeId);
  }

  loadPhones(employeeId: number): void {
    this.phonesLoading.set(true);
    this.phonesError.set(null);
    this.api
      .phones(employeeId)
      .pipe(
        finalize(() => this.phonesLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.selected.set(result.employee);
          this.phones.set(result.phones);
        },
        error: (error: unknown) => this.phonesError.set(problemMessage(toApiProblem(error), 'The phone numbers could not be loaded.')),
      });
  }

  /** The number as the mask of the employee's country shows it. */
  numberText(value: unknown): string {
    return formatPhone(String(value ?? ''), this.selected()?.phoneMask);
  }

  phoneActions(): RowActionItem[] {
    return this.canUpdate()
      ? [
          { id: 'open', label: 'Edit', icon: 'edit', testId: 'phone-edit' },
          { id: 'delete', label: 'Delete', icon: 'delete', tone: 'danger', testId: 'phone-delete' },
        ]
      : [{ id: 'open', label: 'View', icon: 'view', testId: 'phone-view' }];
  }

  onPhoneAction(id: string, row: Record<string, unknown>): void {
    const phone = this.phones().find((p) => p.phoneId === row['phoneId']);
    if (!phone) return;
    if (id === 'open') this.openForm(this.canUpdate() ? 'edit' : 'view', phone);
    if (id === 'delete' && this.canUpdate()) this.deletePhone(phone);
  }

  addPhone(): void {
    if (this.canUpdate() && this.selected()) this.openForm('create');
  }

  private openForm(mode: EmployeePhoneDialogMode, phone?: EmployeePhone): void {
    const employee = this.selected();
    if (!employee) return;
    this.dialogs
      .open<EmployeePhoneFormDialogResult, EmployeePhoneFormDialogData>(EmployeePhoneFormDialogComponent, {
        data: {
          mode,
          employee,
          phone,
          phoneTypes: this.phoneTypes(),
          carriers: this.carriers(),
          otherTypeCodes: this.phones()
            .filter((p) => p.phoneId !== phone?.phoneId)
            .map((p) => p.typeCode),
        },
        size: 'md',
        ariaLabel: mode === 'create' ? 'Add Phone Number' : mode === 'edit' ? 'Edit Phone Number' : 'View Phone Number',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.loadPhones(employee.employeeId);
      });
  }

  private deletePhone(phone: EmployeePhone): void {
    const employee = this.selected();
    if (!employee) return;
    this.confirmations
      .confirm({ title: 'Confirm Delete', message: CONFIRM_DELETE_MESSAGE, confirmLabel: 'Delete', tone: 'danger' })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.delete(employee.employeeId, phone.phoneId)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success('Successfully saved changes.');
          this.loadPhones(employee.employeeId);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          this.toasts.error(problemMessage(problem, 'The phone number could not be deleted.'));
          this.loadPhones(employee.employeeId);
        },
      });
  }

  private clearResults(): void {
    this.employees.set(null);
    this.selected.set(null);
    this.phones.set([]);
    this.phonesError.set(null);
  }
}
