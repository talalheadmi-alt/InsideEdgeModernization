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
import { DataTableColumn, DataTableComponent, DataTableSort } from '../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { PaginationComponent } from '../../../../shared/components/ui/pagination/pagination.component';
import { RowActionItem, RowActionsMenuComponent } from '../../../../shared/components/ui/row-actions-menu/row-actions-menu.component';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { SwitchComponent } from '../../../../shared/components/ui/switch/switch.component';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { PAGE_SIZE_OPTIONS } from '../../state/setup-list-state';
import { ShiftParameterDialogData, ShiftParameterDialogMode, ShiftParameterDialogResult, ShiftParameterFormDialogComponent } from './shift-parameter-form-dialog.component';
import { ShiftTemplateDatesDialogComponent, ShiftTemplateDatesDialogData, ShiftTemplateDatesDialogResult } from './shift-template-dates-dialog.component';
import { ShiftTemplateDialogData, ShiftTemplateDialogMode, ShiftTemplateDialogResult, ShiftTemplateFormDialogComponent } from './shift-template-form-dialog.component';
import { ShiftTemplatesApiService } from '../services/shift-templates-api.service';
import {
  PagedTechnicians,
  RecurrenceLookup,
  SHIFT_TEMPLATE_MENU,
  ShiftTechnician,
  ShiftTemplateDetails,
  ShiftTemplateRow,
  TechnicianSearchResult,
} from '../models/shift-templates.models';
import { PARAMETER_REQUIRED_MESSAGE, amountText, hasCurrentTemplate, isCurrentOrFuture } from '../rules/shift-templates.rules';

/** The legacy Tech grid (gdvTech). */
export const TECHNICIAN_COLUMNS: DataTableColumn[] = [
  { key: 'employeeId', label: 'Tech Id', kind: 'integer', sortable: true },
  { key: 'fullName', label: 'Tech Name', sortable: true },
  { key: 'city', label: 'City', sortable: true },
  { key: 'state', label: 'State', sortable: true },
  { key: 'zip', label: 'Zip', sortable: true },
  { key: 'country', label: 'Country', sortable: true },
  { key: 'activeIndicator', label: 'Active', kind: 'flag', sortable: true },
  { key: 'consultantIndicator', label: 'Consultant', kind: 'flag', sortable: true },
  { key: 'zone', label: 'Zone', kind: 'integer', sortable: true },
  { key: 'titleDescription', label: 'Emp Title', sortable: true },
];

/** The legacy Shift Template grid (gdvTemplate), in its column order and with its headers. */
export const TEMPLATE_COLUMNS: DataTableColumn[] = [
  { key: 'employeeId', label: 'Emp Id', kind: 'integer' },
  { key: 'startDate', label: 'Sched Start Dt', kind: 'date' },
  { key: 'endDate', label: 'Sched End Dt', kind: 'date' },
  { key: 'recurrence', label: 'Recurrence' },
  { key: 'startTime', label: 'Start Time' },
  { key: 'endTime', label: 'End Time' },
  { key: 'travelToHours', label: 'Travel To Hrs', kind: 'decimal', scale: 2 },
  { key: 'travelFromHours', label: 'Travel From Hrs', kind: 'decimal', scale: 2 },
  { key: 'travelMaxHours', label: 'Travel Max Hrs', kind: 'decimal', scale: 2 },
  { key: 'snapTimeHours', label: 'Snap Time Hrs', kind: 'decimal', scale: 2 },
  { key: 'costPerKm', label: 'Cost Km', kind: 'decimal', scale: 2 },
  { key: 'costPerHour', label: 'Cost Hrs', kind: 'decimal', scale: 2 },
  { key: 'costOvertime', label: 'Cost OT', kind: 'decimal', scale: 2 },
  { key: 'alternateTravelToHours', label: 'Alt Travel To Hrs', kind: 'decimal', scale: 2 },
  { key: 'overtimeHours', label: 'OverTime Hrs', kind: 'decimal', scale: 2 },
];

const PAGE_SIZE = 25;

/**
 * Maintain > Field Technicians > Shift Template (legacy ShiftPlanner\EmpShiftTemplate, menu "EmpShiftTemplate"): pick a
 * technician, then keep its Shift Parameter (the default times, hours and costs) and its template rows (one per
 * recurrence between two dates). Add Template creates a new template from the parameter and ends the current one the
 * day before. The legacy grids were saved together; here every popup saves on its own. Read-only without Update.
 */
@Component({
  selector: 'app-shift-templates-list',
  imports: [
    AlertComponent,
    ButtonComponent,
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
  templateUrl: './shift-templates-list.component.html',
})
export class ShiftTemplatesListComponent {
  private readonly api = inject(ShiftTemplatesApiService);
  private readonly dialogs = inject(DialogService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly lastName$ = new Subject<string>();

  readonly title = 'Shift Template';
  readonly technicianColumns = TECHNICIAN_COLUMNS;
  readonly templateColumns = TEMPLATE_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;

  readonly employeeIdText = signal('');
  readonly lastNameText = signal('');
  readonly matches = signal<TechnicianSearchResult[]>([]);
  /** The Tech Id the list is filtered on (null: every technician). */
  readonly employeeIdFilter = signal<number | null>(null);
  readonly sort = signal<DataTableSort | null>(null);
  readonly pageSize = signal(PAGE_SIZE);

  readonly technicians = signal<PagedTechnicians | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly selected = signal<ShiftTechnician | null>(null);
  readonly details = signal<ShiftTemplateDetails | null>(null);
  readonly detailsLoading = signal(false);
  readonly detailsError = signal<string | null>(null);
  readonly templateError = signal<string | null>(null);
  /** Legacy "Display Current Template" (checked by default). */
  readonly currentOnly = signal(true);
  readonly recurrences = signal<RecurrenceLookup[]>([]);
  readonly canUpdate = signal(false);

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('shift-templates'));
  readonly technicianRows = computed(() => (this.technicians()?.items ?? []) as unknown as Record<string, unknown>[]);
  readonly visibleTemplates = computed(() => {
    const details = this.details();
    if (!details) return [];
    return this.currentOnly() ? details.templates.filter((row) => isCurrentOrFuture(row, details.today)) : details.templates;
  });
  readonly templateRows = computed(() => this.visibleTemplates() as unknown as Record<string, unknown>[]);
  readonly matchOptions = computed(() =>
    this.matches().map((m) => ({ value: String(m.employeeId), label: `${m.lastName}, ${m.firstName} (${m.employeeId})${m.employeeTypeDescription ? ' - ' + m.employeeTypeDescription : ''}` })),
  );
  /** The Shift Parameter group of the legacy screen, in its layout order. */
  readonly parameterFields = computed(() => {
    const parameter = this.details()?.parameter;
    if (!parameter) return [];
    return [
      { label: 'Travel From Hrs', value: amountText(parameter.travelFromHours) },
      { label: 'Travel To Hrs', value: amountText(parameter.travelToHours) },
      { label: 'Travel Max Hrs', value: amountText(parameter.travelMaxHours) },
      { label: 'Alt Travel To Hrs', value: amountText(parameter.alternateTravelToHours) },
      { label: 'Start Time', value: parameter.startTime },
      { label: 'End Time', value: parameter.endTime },
      { label: 'SnapTime', value: amountText(parameter.snapTimeHours) },
      { label: 'OverTime Hrs', value: amountText(parameter.overtimeHours) },
      { label: 'Cost Km', value: amountText(parameter.costPerKm) },
      { label: 'Cost Hrs', value: amountText(parameter.costPerHour) },
      { label: 'Cost OT', value: amountText(parameter.costOvertime) },
      { label: 'ARS Valid Ind', value: this.details()?.arsValidIndicator === 'Y' ? 'Yes' : 'No' },
      { label: 'Last Upd By', value: parameter.lastUpdateName || String(parameter.lastUpdateUserId) },
      { label: 'Last Upd Dt', value: formatLegacyDateTime(parameter.lastUpdateDate) },
    ];
  });

  readonly technicianKey = (row: Record<string, unknown>): string => String(row['employeeId']);
  readonly technicianRowClass = (row: Record<string, unknown>): string => (row['employeeId'] === this.selected()?.employeeId ? 'bg-brand-50/60 dark:bg-brand-500/10' : '');
  readonly templateKey = (row: Record<string, unknown>): string => String(row['templateId']);
  readonly templateRowClass = (row: Record<string, unknown>): string => (row['editable'] === 'None' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(SHIFT_TEMPLATE_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));

    this.api.recurrences().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (recurrences) => this.recurrences.set(recurrences), error: () => undefined });

    this.lastName$
      .pipe(
        debounceTime(300),
        map((text) => text.trim()),
        distinctUntilChanged(),
        switchMap((text) => (text ? this.api.searchByLastName(text).pipe(catchError(() => of<TechnicianSearchResult[]>([]))) : of<TechnicianSearchResult[]>([]))),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((matches) => this.matches.set(matches));

    // Legacy: the screen opens with every technician listed.
    this.loadTechnicians(1);
  }

  onEmployeeIdInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const digits = input.value.replace(/\D/g, '').slice(0, 9);
    if (digits !== input.value) input.value = digits;
    this.employeeIdText.set(digits);
  }

  onLastNameInput(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.lastNameText.set(text);
    this.lastName$.next(text);
  }

  /** Retrieve: the technician of the Tech Id, or every technician when it is blank. */
  retrieve(): void {
    const id = Number(this.employeeIdText());
    this.employeeIdFilter.set(Number.isInteger(id) && id > 0 ? id : null);
    this.loadTechnicians(1, this.employeeIdFilter() !== null);
  }

  /** Picking a last name lists that technician and opens it. */
  pickMatch(employeeId: string): void {
    this.employeeIdText.set(employeeId);
    this.lastNameText.set('');
    this.matches.set([]);
    this.retrieve();
  }

  /** Legacy Reset: every technician again, nothing selected. */
  reset(): void {
    this.employeeIdText.set('');
    this.lastNameText.set('');
    this.matches.set([]);
    this.employeeIdFilter.set(null);
    this.sort.set(null);
    this.clearSelection();
    this.loadTechnicians(1);
  }

  onSortChange(sort: DataTableSort | null): void {
    this.sort.set(sort);
    this.loadTechnicians(1);
  }

  onPageChange(page: number): void {
    this.loadTechnicians(page);
  }

  onPageSizeChange(pageSize: number): void {
    this.pageSize.set(pageSize);
    this.loadTechnicians(1);
  }

  technicianActions(): RowActionItem[] {
    return [{ id: 'open', label: 'Shift template', icon: 'view', testId: 'technician-open' }];
  }

  onTechnicianAction(id: string, row: Record<string, unknown>): void {
    if (id !== 'open') return;
    const technician = this.technicians()?.items.find((t) => t.employeeId === row['employeeId']);
    if (technician) this.selectTechnician(technician);
  }

  selectTechnician(technician: ShiftTechnician): void {
    this.selected.set(technician);
    this.details.set(null);
    this.templateError.set(null);
    this.loadDetails(technician.employeeId);
  }

  loadDetails(employeeId: number): void {
    this.detailsLoading.set(true);
    this.detailsError.set(null);
    this.api
      .details(employeeId)
      .pipe(
        finalize(() => this.detailsLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (details) => {
          this.details.set(details);
          this.selected.set(details.technician);
        },
        error: (error: unknown) => this.detailsError.set(problemMessage(toApiProblem(error), 'The shift template of the technician could not be loaded.')),
      });
  }

  setCurrentOnly(value: boolean): void {
    this.currentOnly.set(value);
  }

  /** The Shift Parameter popup: Add without a parameter, Edit with one (View without Update). */
  openParameter(): void {
    const details = this.details();
    if (!details) return;
    const mode: ShiftParameterDialogMode = details.parameter ? (this.canUpdate() ? 'edit' : 'view') : 'create';
    if (mode === 'create' && !this.canUpdate()) return;
    this.dialogs
      .open<ShiftParameterDialogResult, ShiftParameterDialogData>(ShiftParameterFormDialogComponent, {
        data: { mode, technician: details.technician, parameter: details.parameter, arsValidIndicator: details.arsValidIndicator },
        size: 'lg',
        ariaLabel: mode === 'create' ? 'Add Shift Parameter' : mode === 'edit' ? 'Edit Shift Parameter' : 'View Shift Parameter',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.loadDetails(details.technician.employeeId);
      });
  }

  /** Legacy Add: one new template row with the Shift Parameter values (the parameter must exist). */
  addRow(): void {
    const details = this.details();
    if (!details || !this.canUpdate() || !this.checkParameter(details)) return;
    this.openRow('create', details);
  }

  /** Legacy Add Template: the "Enter Template Dates" popup (the parameter must exist). */
  addTemplate(): void {
    const details = this.details();
    if (!details || !this.canUpdate() || !this.checkParameter(details)) return;
    this.dialogs
      .open<ShiftTemplateDatesDialogResult, ShiftTemplateDatesDialogData>(ShiftTemplateDatesDialogComponent, {
        data: { technician: details.technician, recurrences: this.recurrences(), currentTemplate: hasCurrentTemplate(details.templates, details.today), today: details.today },
        size: 'md',
        ariaLabel: 'Enter Template Dates',
        disableClose: true,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result?.kind === 'saved') {
          this.details.set(result.details);
          this.selected.set(result.details.technician);
        } else if (result) {
          this.loadDetails(details.technician.employeeId);
        }
      });
  }

  templateActions(row: Record<string, unknown>): RowActionItem[] {
    return this.canUpdate() && row['editable'] !== 'None'
      ? [{ id: 'open', label: 'Edit', icon: 'edit', testId: 'row-edit' }]
      : [{ id: 'open', label: 'View', icon: 'view', testId: 'row-view' }];
  }

  onTemplateAction(id: string, row: Record<string, unknown>): void {
    const details = this.details();
    const template = details?.templates.find((t) => t.templateId === row['templateId']);
    if (id !== 'open' || !details || !template) return;
    this.openRow(this.canUpdate() && template.editable !== 'None' ? 'edit' : 'view', details, template);
  }

  private openRow(mode: ShiftTemplateDialogMode, details: ShiftTemplateDetails, row?: ShiftTemplateRow): void {
    this.templateError.set(null);
    this.dialogs
      .open<ShiftTemplateDialogResult, ShiftTemplateDialogData>(ShiftTemplateFormDialogComponent, {
        data: {
          mode,
          technician: details.technician,
          parameter: details.parameter,
          row,
          otherRows: details.templates.filter((t) => t.templateId !== row?.templateId),
          recurrences: this.recurrences(),
          today: details.today,
        },
        size: 'lg',
        ariaLabel: mode === 'create' ? 'Add Template Row' : mode === 'edit' ? 'Edit Template Row' : 'View Template Row',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.loadDetails(details.technician.employeeId);
      });
  }

  /** Legacy IsParamEdited: template rows need a saved Shift Parameter. */
  private checkParameter(details: ShiftTemplateDetails): boolean {
    if (details.parameter) return true;
    this.templateError.set(PARAMETER_REQUIRED_MESSAGE);
    return false;
  }

  private loadTechnicians(page: number, openSingle = false): void {
    const sort = this.sort();
    this.error.set(null);
    this.loading.set(true);
    this.api
      .technicians({
        page,
        pageSize: this.pageSize(),
        employeeId: this.employeeIdFilter() ?? undefined,
        sortBy: sort?.key,
        desc: sort ? sort.direction === 'desc' : undefined,
      })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.technicians.set(result);
          if (openSingle && result.items.length === 1) this.selectTechnician(result.items[0]);
          else if (openSingle) this.clearSelection();
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The technicians could not be loaded.')),
      });
  }

  private clearSelection(): void {
    this.selected.set(null);
    this.details.set(null);
    this.detailsError.set(null);
    this.templateError.set(null);
  }
}
