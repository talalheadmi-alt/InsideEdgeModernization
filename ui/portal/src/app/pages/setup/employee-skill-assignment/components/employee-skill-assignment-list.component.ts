import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, debounceTime, distinctUntilChanged, filter, finalize, map, of, switchMap } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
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
import { formatPhone } from '../../employee-phone-numbers/rules/employee-phone-numbers.rules';
import { PAGE_SIZE_OPTIONS } from '../../state/setup-list-state';
import { EmployeeSkillAddDialogComponent, SkillAddDialogData, SkillAddDialogResult } from './employee-skill-add-dialog.component';
import { EmployeeSkillEditDialogComponent, SkillEditDialogData, SkillEditDialogMode, SkillEditDialogResult } from './employee-skill-edit-dialog.component';
import { EmployeeSkillAssignmentApiService } from '../services/employee-skill-assignment-api.service';
import {
  DispatchZoneLookup,
  EMPLOYEE_SKILL_ASSIGNMENT_MENU,
  EmployeeSearchResult,
  EmployeeSkillAssignment,
  EmployeeTypeLookup,
  PagedAssignments,
  ProficiencyLookup,
  RegionLookup,
  SkillFilter,
  SkillLookup,
  SkillSearchMode,
} from '../models/employee-skill-assignment.models';
import { ENTER_EMPLOYEE_ID_MESSAGE, SAVED_MESSAGE, SELECT_ROW_TO_DELETE_MESSAGE, assignmentKey, proficiencyText } from '../rules/employee-skill-assignment.rules';

/** The legacy "<ALL>" entries of the Zone, Region and Employee Skill lists. */
export const ALL_OPTION = '';
/** The legacy default employee type of the search. */
export const DEFAULT_EMPLOYEE_TYPE = 'TECH';

const PAGE_SIZE = 50;

export const ASSIGNMENT_COLUMNS: DataTableColumn[] = [
  { key: 'select', label: '' },
  { key: 'employeeId', label: 'Emp Id', kind: 'integer' },
  { key: 'employeeName', label: 'Employee Name' },
  { key: 'regionDescription', label: 'Region' },
  { key: 'titleDescription', label: 'Employee Title' },
  { key: 'employeeTypeCode', label: 'Employee Type' },
  { key: 'city', label: 'Employee City' },
  { key: 'state', label: 'State' },
  { key: 'zip', label: 'Zip' },
  { key: 'consultantIndicator', label: 'Cons?' },
  { key: 'phone', label: 'Phone' },
  { key: 'skillCode', label: 'Employee Skill' },
  { key: 'skillDescription', label: 'Emp Skill Desc' },
  { key: 'skillActiveIndicator', label: 'Code Active?', kind: 'flag' },
  { key: 'proficiency', label: 'Emp Skill Proficiency' },
  { key: 'dispatchZoneDescription', label: 'Dispatch Zone' },
  { key: 'startDate', label: 'Start Date', kind: 'date' },
  { key: 'endDate', label: 'End Date', kind: 'date' },
];

/**
 * Maintain > Employees > Assign Skill Codes (legacy Employee Skill Assignment): find an employee, or the active employees
 * of a dispatch zone, region and type, with the skills they have; add skills, change a skill's proficiency and dates, and
 * delete skills. The legacy grid saved all edits at once; here each Add, Edit and Delete is saved on its own.
 */
@Component({
  selector: 'app-employee-skill-assignment-list',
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
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './employee-skill-assignment-list.component.html',
})
export class EmployeeSkillAssignmentListComponent {
  private readonly api = inject(EmployeeSkillAssignmentApiService);
  private readonly dialogs = inject(DialogService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly lastName$ = new Subject<string>();

  readonly title = 'Assign Skill Codes';
  readonly columns = ASSIGNMENT_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly modeOptions: { value: SkillSearchMode; label: string }[] = [
    { value: 'id', label: 'Employee Id' },
    { value: 'lastName', label: 'Employee Last Name' },
    { value: 'all', label: 'All Employees' },
  ];

  readonly mode = signal<SkillSearchMode>('id');
  readonly employeeIdText = signal('');
  readonly lastNameText = signal('');
  readonly matches = signal<EmployeeSearchResult[]>([]);
  readonly employeeName = signal<string | null>(null);
  readonly employeeType = signal(DEFAULT_EMPLOYEE_TYPE);
  readonly dispatchZone = signal(ALL_OPTION);
  readonly region = signal(ALL_OPTION);
  readonly skillCode = signal(ALL_OPTION);

  readonly skills = signal<SkillLookup[]>([]);
  readonly proficiencies = signal<ProficiencyLookup[]>([]);
  readonly employeeTypes = signal<EmployeeTypeLookup[]>([]);
  readonly regions = signal<RegionLookup[]>([]);
  readonly dispatchZones = signal<DispatchZoneLookup[]>([]);

  readonly result = signal<PagedAssignments | null>(null);
  readonly pageSize = signal(PAGE_SIZE);
  readonly selected = signal<ReadonlySet<string>>(new Set());
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);
  /** The search of the last Retrieve (the list and the Add pop-up use it). */
  private lastFilter: SkillFilter = {};

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('employee-skill-assignment'));
  readonly rows = computed(() => (this.result()?.items ?? []) as unknown as Record<string, unknown>[]);
  readonly skillOptions = computed(() => [{ value: ALL_OPTION, label: '<ALL>' }, ...this.skills().map((s) => ({ value: s.code.trim(), label: `${s.code.trim()} - ${s.description}${s.activeIndicator === 'Y' ? '' : ' (inactive)'}` }))]);
  readonly employeeTypeOptions = computed(() => this.employeeTypes().map((t) => ({ value: t.code, label: `${t.code} - ${t.description}` })));
  readonly regionOptions = computed(() => [{ value: ALL_OPTION, label: '<ALL>' }, ...this.regions().map((r) => ({ value: String(r.region), label: r.description }))]);
  readonly dispatchZoneOptions = computed(() => [{ value: ALL_OPTION, label: '<ALL>' }, ...this.dispatchZones().map((z) => ({ value: String(z.dispatchZone), label: z.description }))]);
  readonly matchOptions = computed(() =>
    this.matches().map((m) => ({ value: String(m.employeeId), label: `${m.lastName}, ${m.firstName} (${m.employeeId})${m.employeeTypeDescription ? ' - ' + m.employeeTypeDescription : ''}` })),
  );
  readonly total = computed(() => this.result()?.totalCount ?? 0);
  readonly selectedCount = computed(() => this.selected().size);
  readonly pageSelected = computed(() => this.rows().length > 0 && this.rows().every((row) => this.isSelected(row)));
  readonly rowKey = (row: Record<string, unknown>): string => assignmentKey(Number(row['employeeId']), String(row['skillCode']));
  readonly rowClass = (row: Record<string, unknown>): string => (row['skillActiveIndicator'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(EMPLOYEE_SKILL_ASSIGNMENT_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));

    this.api.skills().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (skills) => this.skills.set(skills), error: () => undefined });
    this.api.proficiencies().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (p) => this.proficiencies.set(p), error: () => undefined });
    this.api.employeeTypes().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (types) => this.employeeTypes.set(types), error: () => undefined });
    this.api.regions().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (regions) => this.regions.set(regions), error: () => undefined });
    this.api.dispatchZones().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (zones) => this.dispatchZones.set(zones), error: () => undefined });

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

  /** Legacy "Search by" combo: the zone, region and type lists belong to All Employees. */
  setMode(mode: string): void {
    if (mode !== 'id' && mode !== 'lastName' && mode !== 'all') return;
    this.mode.set(mode);
    this.employeeIdText.set('');
    this.lastNameText.set('');
    this.matches.set([]);
    this.employeeName.set(null);
    this.dispatchZone.set(ALL_OPTION);
    this.region.set(ALL_OPTION);
    this.clearResult();
  }

  onEmployeeIdInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const digits = input.value.replace(/\D/g, '').slice(0, 9);
    if (digits !== input.value) input.value = digits;
    this.employeeIdText.set(digits);
    this.employeeName.set(null);
    this.clearResult();
  }

  onLastNameInput(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.lastNameText.set(text);
    this.employeeIdText.set('');
    this.clearResult();
    this.lastName$.next(text);
  }

  /** Legacy: picking a last name switches to "Employee Id" with the id and the name filled in. */
  pickMatch(employeeId: string): void {
    const match = this.matches().find((m) => String(m.employeeId) === employeeId);
    this.employeeIdText.set(employeeId);
    this.employeeName.set(match ? `${match.lastName}, ${match.firstName}` : null);
    this.mode.set('id');
    this.matches.set([]);
    this.lastNameText.set('');
    this.retrieve();
  }

  setSelect(field: 'employeeType' | 'dispatchZone' | 'region' | 'skillCode', value: string): void {
    this[field].set(value);
    this.clearResult();
  }

  /** Legacy Retrieve. */
  retrieve(page = 1): void {
    const mode = this.mode();
    const employeeId = Number(this.employeeIdText());
    if (mode !== 'all' && !(Number.isInteger(employeeId) && employeeId > 0)) {
      this.error.set(ENTER_EMPLOYEE_ID_MESSAGE);
      return;
    }
    this.lastFilter = {
      employeeId: mode === 'all' ? undefined : employeeId,
      employeeType: mode === 'all' && this.employeeType() ? this.employeeType() : undefined,
      dispatchZone: mode === 'all' && this.dispatchZone() ? Number(this.dispatchZone()) : undefined,
      region: mode === 'all' && this.region() ? Number(this.region()) : undefined,
      skillCode: this.skillCode() || undefined,
    };
    this.error.set(null);
    this.loading.set(true);
    this.api
      .assignments({ ...this.lastFilter, page, pageSize: this.pageSize() })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.result.set(result);
          this.selected.set(new Set());
          if (mode !== 'all' && !this.employeeName()) this.showEmployeeName(employeeId, result);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The employee skills could not be loaded.')),
      });
  }

  /** Legacy Reset. */
  reset(): void {
    this.setMode('id');
    this.employeeType.set(DEFAULT_EMPLOYEE_TYPE);
    this.skillCode.set(ALL_OPTION);
    this.error.set(null);
  }

  onPageChange(page: number): void {
    this.retrieve(page);
  }

  onPageSizeChange(pageSize: number): void {
    this.pageSize.set(pageSize);
    this.retrieve(1);
  }

  isSelected(row: Record<string, unknown>): boolean {
    return this.selected().has(this.rowKey(row));
  }

  toggle(row: Record<string, unknown>, checked: boolean): void {
    const next = new Set(this.selected());
    if (checked) next.add(this.rowKey(row));
    else next.delete(this.rowKey(row));
    this.selected.set(next);
  }

  /** Legacy Select All / UnSelect All (the rows of the page). */
  toggleAll(): void {
    const select = !this.pageSelected();
    this.selected.set(select ? new Set(this.rows().map((row) => this.rowKey(row))) : new Set());
  }

  phoneText(row: unknown): string {
    const assignment = row as EmployeeSkillAssignment;
    return formatPhone(assignment.phone, assignment.phoneMask);
  }

  proficiencyText(value: unknown): string {
    return proficiencyText(typeof value === 'number' ? value : Number(value));
  }

  actionsFor(): RowActionItem[] {
    return this.canUpdate()
      ? [
          { id: 'open', label: 'Edit', icon: 'edit', testId: 'skill-edit' },
          { id: 'delete', label: 'Delete', icon: 'delete', tone: 'danger', testId: 'skill-delete' },
        ]
      : [{ id: 'open', label: 'View', icon: 'view', testId: 'skill-view' }];
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    const assignment = this.result()?.items.find((a) => this.rowKey(a as unknown as Record<string, unknown>) === this.rowKey(row));
    if (!assignment) return;
    if (id === 'open') this.openEdit(this.canUpdate() ? 'edit' : 'view', assignment);
    if (id === 'delete' && this.canUpdate()) this.confirmDelete([assignment]);
  }

  /** Legacy Add: pick a skill and the employees that get it. */
  add(): void {
    if (!this.canUpdate()) return;
    this.dialogs
      .open<SkillAddDialogResult, SkillAddDialogData>(EmployeeSkillAddDialogComponent, {
        data: { filter: { ...this.lastFilter, skillCode: undefined }, skills: this.skills(), proficiencies: this.proficiencies() },
        size: 'xl',
        ariaLabel: 'Add Skill Codes',
        disableClose: true,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((outcome) => {
        if (outcome) this.retrieve(this.result()?.page ?? 1);
      });
  }

  /** Legacy Delete: the ticked rows. */
  deleteSelected(): void {
    if (!this.canUpdate()) return;
    const chosen = (this.result()?.items ?? []).filter((a) => this.selected().has(assignmentKey(a.employeeId, a.skillCode)));
    if (!chosen.length) {
      this.error.set(SELECT_ROW_TO_DELETE_MESSAGE);
      return;
    }
    this.confirmDelete(chosen);
  }

  private openEdit(mode: SkillEditDialogMode, assignment: EmployeeSkillAssignment): void {
    this.dialogs
      .open<SkillEditDialogResult, SkillEditDialogData>(EmployeeSkillEditDialogComponent, {
        data: { mode, assignment, proficiencies: this.proficiencies() },
        size: 'lg',
        ariaLabel: mode === 'edit' ? 'Edit Skill' : 'View Skill',
        disableClose: mode === 'edit',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((outcome) => {
        if (outcome) this.retrieve(this.result()?.page ?? 1);
      });
  }

  private confirmDelete(assignments: EmployeeSkillAssignment[]): void {
    const count = assignments.length;
    this.confirmations
      .confirm({
        title: 'Delete',
        message: count === 1 ? 'The selected skill will be deleted from the employee. Do you want to continue?' : `The ${count} selected skills will be deleted from their employees. Do you want to continue?`,
        confirmLabel: 'Delete',
        tone: 'danger',
      })
      .pipe(
        filter(Boolean),
        switchMap(() =>
          this.api.save({
            changes: assignments.map((a) => ({ mode: 'D' as const, employeeId: a.employeeId, skillCode: a.skillCode.trim(), rowVersion: a.rowVersion })),
          }),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success(SAVED_MESSAGE);
          this.retrieve(this.result()?.page ?? 1);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          this.error.set(
            problem.code === ProblemCodes.concurrencyConflict
              ? 'A skill was changed or removed by another user. The list was reloaded; try again.'
              : problemMessage(problem, 'The skills could not be deleted.'),
          );
          this.retrieve(this.result()?.page ?? 1);
        },
      });
  }

  /** The legacy name label of the Employee Id search (the first row, or a lookup when the employee has no skills). */
  private showEmployeeName(employeeId: number, result: PagedAssignments): void {
    const first = result.items[0];
    if (first) {
      this.employeeName.set(first.employeeName);
      return;
    }
    this.api
      .employee(employeeId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (employee) => this.employeeName.set(`${employee.lastName}, ${employee.firstName}`), error: () => undefined });
  }

  private clearResult(): void {
    this.result.set(null);
    this.selected.set(new Set());
  }
}
