import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, filter, finalize, of } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableCellDirective, DataTableColumn, DataTableComponent, DataTableSort } from '../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { PaginationComponent } from '../../../../shared/components/ui/pagination/pagination.component';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { PAGE_SIZE_OPTIONS } from '../../state/setup-list-state';
import { UnassignedDialogData, UnassignedDialogResult, UnassignedZipCodesDialogComponent } from './unassigned-zip-codes-dialog.component';
import { ZipCodeAssignmentApiService } from '../services/zip-code-assignment-api.service';
import {
  AssignedZipCode,
  Paged,
  StateOption,
  TechnicianOption,
  ZIP_CODE_ASSIGNMENT_MENU,
  ZipAction,
  ZipAssignOption,
  ZipCodeCandidate,
  ZipCodeFilter,
  ZipCodeSelection,
  ZipCountry,
  ZipSortKey,
} from '../models/zip-code-assignment.models';
import {
  ACTION_OPTIONS,
  CANNOT_ERASE_MESSAGE,
  CONCURRENCY_MESSAGE,
  COUNTRY_OPTIONS,
  NO_UNASSIGNED_PERMISSION_MESSAGE,
  NO_ZIP_CODES_FOUND_MESSAGE,
  SELECT_REASSIGN_TO_MESSAGE,
  SELECT_ZIP_CODES_MESSAGE,
  ZIP_MASKS,
  assignOptionsFor,
  assignedMessage,
  buildFilter,
  cannotReassignMessage,
  cleanZipInput,
  erasedAllMessage,
  erasedPortionMessage,
  formatZip,
  notAssignedMessage,
  reassignedMessage,
  selectedCaption,
  selectionError,
  selectionKey,
  stateCaption,
  takesSeveralStates,
  toSelection,
  valueCaption,
  zipPlaceholder,
} from '../rules/zip-code-assignment.rules';
import { ZipCodeTechnicianPickerComponent } from './zip-code-technician-picker.component';

const PAGE_SIZE = 50;

type Row = Record<string, unknown>;

/** Legacy assigned grid (GetTechAreaDetails): USA and Canada columns. */
export function assignedColumnsFor(country: ZipCountry): DataTableColumn[] {
  return country === 'US'
    ? [
        { key: 'zip', label: 'Zip Code', sortable: true },
        { key: 'zone', label: 'Zone', kind: 'integer', sortable: true },
        { key: 'county', label: 'County', sortable: true },
        { key: 'state', label: 'State', sortable: true },
        { key: 'areaCode', label: 'Area Code', sortable: true },
        { key: 'fips', label: 'Fips', sortable: true },
      ]
    : [
        { key: 'zip', label: 'Zip Code', sortable: true },
        { key: 'zone', label: 'Zone', kind: 'integer', sortable: true },
        { key: 'state', label: 'Province', sortable: true },
        { key: 'city', label: 'Municipality', sortable: true },
        { key: 'areaCode', label: 'Area Code', sortable: true },
      ];
}

/** Legacy Retrieve grid (DisplayZipList): the zip codes of the filter, their employee and the Reassign(Y/N) tick box. */
export function candidateColumnsFor(country: ZipCountry): DataTableColumn[] {
  const employee: DataTableColumn[] = [
    { key: 'employeeId', label: 'Emp Id', kind: 'integer', sortable: true },
    { key: 'employeeName', label: 'Employee Name', sortable: true },
    { key: 'select', label: 'Reassign(Y/N)' },
  ];
  return country === 'US'
    ? [
        { key: 'zip', label: 'Zip Code', sortable: true },
        { key: 'zone', label: 'Zone', kind: 'integer', sortable: true },
        { key: 'fips', label: 'Fips', sortable: true },
        { key: 'county', label: 'County', sortable: true },
        { key: 'state', label: 'State', sortable: true },
        { key: 'areaCode', label: 'Area Code', sortable: true },
        ...employee,
      ]
    : [
        { key: 'zip', label: 'Zip Code', sortable: true },
        { key: 'zone', label: 'Zone', kind: 'integer', sortable: true },
        { key: 'state', label: 'Province', sortable: true },
        { key: 'city', label: 'Municipality', sortable: true },
        { key: 'areaCode', label: 'Area Code', sortable: true },
        ...employee,
      ];
}

/**
 * Maintain > Field Technicians > Zip Code Assignment (legacy Employee\TechnicianAreaAssign.cs, menu "Technician Area
 * Assignment"). Pick the country and a technician to see the technician's zip codes. With Update permission the Options
 * assign zip codes (Retrieve the zip codes of states, area codes, counties, cities or a zip code block, tick them or
 * Select All, Save), reassign all of them to another technician, or erase all of them or a portion. The Unassigned Zip
 * popup lists the zip codes no technician has.
 */
@Component({
  selector: 'app-zip-code-assignment-list',
  imports: [
    AlertComponent,
    ButtonComponent,
    DataTableCellDirective,
    DataTableComponent,
    InputDirective,
    PageBreadcrumbComponent,
    PaginationComponent,
    SelectFieldComponent,
    SpinnerComponent,
    ZipCodeTechnicianPickerComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './zip-code-assignment-list.component.html',
})
export class ZipCodeAssignmentListComponent {
  private readonly api = inject(ZipCodeAssignmentApiService);
  private readonly dialogs = inject(DialogService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Zip Code Assignment';
  readonly countryOptions = COUNTRY_OPTIONS;
  readonly actionOptions = ACTION_OPTIONS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;

  readonly country = signal<ZipCountry>('US');
  readonly technician = signal<TechnicianOption | null>(null);
  readonly action = signal<ZipAction>('');
  readonly assignOption = signal<ZipAssignOption>('state');
  readonly states = signal<StateOption[]>([]);
  readonly selectedStates = signal<string[]>([]);
  readonly values = signal<string[]>([]);
  readonly valuesLoading = signal(false);
  readonly valueFilter = signal('');
  readonly selectedValues = signal<string[]>([]);
  readonly zipFrom = signal('');
  readonly zipThru = signal('');
  readonly reassignTo = signal<TechnicianOption | null>(null);

  readonly view = signal<'assigned' | 'candidates'>('assigned');
  readonly assigned = signal<Paged<AssignedZipCode> | null>(null);
  readonly assignedSort = signal<DataTableSort | null>(null);
  readonly candidates = signal<Paged<ZipCodeCandidate> | null>(null);
  readonly candidateSort = signal<DataTableSort | null>(null);
  readonly pageSize = signal(PAGE_SIZE);
  readonly selection = signal<ReadonlyMap<string, ZipCodeSelection>>(new Map());
  readonly selectAll = signal(false);

  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);
  readonly unassignedPermission = signal('None');
  /** The filter of the last Retrieve: the rows of the grid and Select All belong to it. */
  private searchFilter: ZipCodeFilter | null = null;

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('zip-code-assignment'));
  readonly assignOptions = computed(() => assignOptionsFor(this.country()));
  readonly stateLabel = computed(() => stateCaption(this.country()));
  readonly stateListLabel = computed(() => (takesSeveralStates(this.assignOption()) ? (this.country() === 'CA' ? 'Province' : 'States') : this.stateLabel()));
  readonly valueLabel = computed(() => valueCaption(this.assignOption(), this.country()));
  readonly selectedLabel = computed(() => selectedCaption(this.assignOption(), this.country()));
  readonly zipMask = computed(() => ZIP_MASKS[this.country()]);
  readonly zipHint = computed(() => zipPlaceholder(this.country()));
  readonly showAssignOption = computed(() => this.action() === 'assign' || this.action() === 'erasePortion');
  readonly showBlock = computed(() => this.showAssignOption() && this.assignOption() === 'zipCodeBlock');
  readonly showLists = computed(() => this.showAssignOption() && this.assignOption() !== 'zipCodeBlock');
  readonly showValues = computed(() => this.showLists() && !takesSeveralStates(this.assignOption()));
  readonly visibleValues = computed(() => {
    const text = this.valueFilter().trim().toUpperCase();
    return text ? this.values().filter((v) => v.toUpperCase().includes(text)) : this.values();
  });
  readonly selectedItems = computed(() => {
    if (takesSeveralStates(this.assignOption())) {
      return this.selectedStates().map((code) => this.stateText(code));
    }
    const state = this.selectedStates()[0] ?? '';
    return this.assignOption() === 'areaCode' ? this.selectedValues().map((value) => `${state} - ${value}`) : this.selectedValues();
  });
  readonly assignedColumns = computed(() => assignedColumnsFor(this.country()));
  readonly candidateColumns = computed(() => candidateColumnsFor(this.country()));
  readonly assignedRows = computed(() => (this.assigned()?.items ?? []) as unknown as Row[]);
  readonly candidateRows = computed(() => (this.candidates()?.items ?? []) as unknown as Row[]);
  readonly assignedTotal = computed(() => this.assigned()?.totalCount ?? 0);
  readonly selectedCount = computed(() => (this.selectAll() ? (this.candidates()?.totalCount ?? 0) : this.selection().size));
  readonly gridHasRows = computed(() => (this.view() === 'candidates' ? this.candidateRows().length : this.assignedRows().length) > 0);
  readonly technicianName = computed(() => this.technician()?.employeeName ?? '');
  readonly assignedEmptyText = computed(() => (this.technician() ? notAssignedMessage(this.technicianName()) : 'Select a technician to see the assigned zip codes.'));
  readonly canSave = computed(() => {
    switch (this.action()) {
      case 'assign':
        return this.view() === 'candidates' && this.selectedCount() > 0;
      case 'reassign':
        return this.reassignTo() !== null;
      case 'eraseAll':
      case 'erasePortion':
        return this.assignedTotal() > 0;
      default:
        return false;
    }
  });
  /** Unsaved choices of the legacy dirty state (ticked rows, a Reassign To technician). */
  readonly dirty = computed(() => (this.action() === 'assign' && this.selectedCount() > 0) || (this.action() === 'reassign' && this.reassignTo() !== null));

  readonly assignedRowKey = (row: Row): string => String(row['zip']);
  readonly candidateRowKey = (row: Row): string =>
    [row['zip'], row['state'], row['fips'], row['county'], row['city'], row['areaCode'], row['employeeId']].map((v) => String(v ?? '')).join('|');
  /** Legacy: the rows of zip codes another employee has are red. */
  readonly candidateRowClass = (row: Row): string => (row['employeeId'] ? 'bg-error-50/60 dark:bg-error-500/10' : '');

  constructor() {
    this.permissions
      .levelOf(ZIP_CODE_ASSIGNMENT_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));
    this.api
      .options()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (options) => this.unassignedPermission.set(options.unassignedZipCodePermission), error: () => this.unassignedPermission.set('None') });
    this.loadStates();
  }

  stateText(code: string): string {
    const state = this.states().find((s) => s.stateCode === code);
    return state ? `${state.stateCode}   ${state.stateName}` : code;
  }

  /** Legacy cmbCountry: a new country starts over (technician, options and lists cleared, its states loaded). */
  setCountry(value: string): void {
    if (value !== 'US' && value !== 'CA') return;
    this.country.set(value);
    this.technician.set(null);
    this.startOver();
    this.assigned.set(null);
    this.loadStates();
  }

  /** Legacy cmbEmpList: the technician's zip codes of the country; the Options start empty. */
  onTechnician(technician: TechnicianOption | null): void {
    this.technician.set(technician);
    this.startOver();
    this.assigned.set(null);
    if (technician) this.loadAssigned(1);
  }

  /** Legacy drdOptions. Reassign and the erase options need assigned zip codes (legacy 830 and 831). */
  setAction(value: string): void {
    const action = (ACTION_OPTIONS.some((o) => o.value === value) ? value : '') as ZipAction;
    if (!this.canUpdate() && action) return;
    this.startOver();
    if ((action === 'reassign' || action === 'eraseAll' || action === 'erasePortion') && this.assignedTotal() === 0) {
      this.error.set(action === 'reassign' ? cannotReassignMessage(this.technicianName()) : CANNOT_ERASE_MESSAGE);
      return;
    }
    this.action.set(action);
  }

  /** Legacy cmbAssignOptions: a new option clears the lists. */
  setAssignOption(value: string): void {
    if (!this.assignOptions().some((o) => o.value === value)) return;
    this.assignOption.set(value as ZipAssignOption);
    this.clearLists();
    this.error.set(null);
  }

  /** By State and By Province: tick several states. */
  toggleState(code: string, checked: boolean): void {
    const next = this.selectedStates().filter((s) => s !== code);
    this.selectedStates.set(checked ? [...next, code] : next);
    this.error.set(null);
  }

  /** The other options: one state, then its area codes, counties, cities or municipalities. */
  pickState(code: string): void {
    if (this.selectedStates()[0] === code) return;
    this.selectedStates.set([code]);
    this.selectedValues.set([]);
    this.valueFilter.set('');
    this.values.set([]);
    this.error.set(null);
    this.loadValues(code);
  }

  isStateSelected(code: string): boolean {
    return this.selectedStates().includes(code);
  }

  toggleValue(value: string, checked: boolean): void {
    const next = this.selectedValues().filter((v) => v !== value);
    this.selectedValues.set(checked ? [...next, value] : next);
    this.error.set(null);
  }

  isValueSelected(value: string): boolean {
    return this.selectedValues().includes(value);
  }

  onValueFilter(event: Event): void {
    this.valueFilter.set((event.target as HTMLInputElement).value);
  }

  /** Legacy ZipCode From and Thru: upper case, digits for USA, letters and digits for Canada. */
  onZipInput(field: 'from' | 'thru', event: Event): void {
    const input = event.target as HTMLInputElement;
    const cleaned = cleanZipInput(input.value, this.country());
    if (cleaned !== input.value) input.value = cleaned;
    (field === 'from' ? this.zipFrom : this.zipThru).set(cleaned);
    this.error.set(null);
  }

  onZipBlur(field: 'from' | 'thru'): void {
    const target = field === 'from' ? this.zipFrom : this.zipThru;
    target.set(formatZip(target(), this.country()));
  }

  onReassignTo(technician: TechnicianOption | null): void {
    this.reassignTo.set(technician);
    this.error.set(null);
  }

  /** Legacy Retrieve (Assign Zipcodes): the zip codes of the selection with their employee. */
  retrieve(): void {
    if (this.action() !== 'assign' || !this.technician()) return;
    const zipFilter = this.currentFilter();
    const message = selectionError(zipFilter);
    if (message) {
      this.error.set(message);
      return;
    }
    this.searchFilter = zipFilter;
    this.selection.set(new Map());
    this.selectAll.set(false);
    this.candidateSort.set(null);
    this.loadCandidates(1, true);
  }

  onAssignedSort(sort: DataTableSort | null): void {
    this.assignedSort.set(sort);
    this.loadAssigned(1);
  }

  onCandidateSort(sort: DataTableSort | null): void {
    this.candidateSort.set(sort);
    this.loadCandidates(1);
  }

  onAssignedPage(page: number): void {
    this.loadAssigned(page);
  }

  onCandidatePage(page: number): void {
    this.loadCandidates(page);
  }

  onPageSize(pageSize: number): void {
    this.pageSize.set(pageSize);
    if (this.view() === 'candidates') this.loadCandidates(1);
    else this.loadAssigned(1);
  }

  isSelected(row: Row): boolean {
    return this.selectAll() || this.selection().has(selectionKey(row as unknown as ZipCodeCandidate));
  }

  toggleRow(row: Row, checked: boolean): void {
    if (this.selectAll()) return;
    const candidate = row as unknown as ZipCodeCandidate;
    const next = new Map(this.selection());
    if (checked) next.set(selectionKey(candidate), toSelection(candidate));
    else next.delete(selectionKey(candidate));
    this.selection.set(next);
  }

  /** Legacy Select All: every zip code of the Retrieve, on every page. */
  selectAllRows(): void {
    this.selectAll.set(true);
    this.selection.set(new Map());
  }

  /** Legacy Cancel Selection. */
  cancelSelection(): void {
    this.selectAll.set(false);
    this.selection.set(new Map());
  }

  /** Legacy Save of the chosen Option. */
  save(): void {
    const technician = this.technician();
    if (!technician || !this.canUpdate() || this.saving()) return;
    this.error.set(null);
    switch (this.action()) {
      case 'assign':
        this.saveAssign(technician);
        break;
      case 'reassign':
        this.saveReassign(technician);
        break;
      case 'eraseAll':
        this.confirmThen(`The entire assignment of ${technician.employeeName} in ${this.countryName()} will be erased. Do you want to continue?`, 'Erase', () =>
          this.run(this.api.erase(technician.employeeId, { entireAssignment: true, filter: { country: this.country() } }), erasedAllMessage(technician.employeeName)),
        );
        break;
      case 'erasePortion': {
        const zipFilter = this.currentFilter();
        const message = selectionError(zipFilter);
        if (message) {
          this.error.set(message);
          return;
        }
        this.confirmThen(`The selected zip codes of ${technician.employeeName} will be erased. Do you want to continue?`, 'Erase', () =>
          this.run(this.api.erase(technician.employeeId, { entireAssignment: false, filter: zipFilter }), erasedPortionMessage(technician.employeeName)),
        );
        break;
      }
    }
  }

  /** Legacy Reset: with unsaved choices ask first (legacy 10003), then start over with USA. */
  reset(): void {
    const answer: Observable<boolean> = this.dirty()
      ? this.confirmations.confirm({ title: 'Reset', message: 'The changes you made are not saved. Do you want to discard them?', confirmLabel: 'Discard' })
      : of(true);
    answer.pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      const countryChanged = this.country() !== 'US';
      this.country.set('US');
      this.technician.set(null);
      this.startOver();
      this.assigned.set(null);
      if (countryChanged) this.loadStates();
    });
  }

  /** Legacy Print (PrintScreen). */
  print(): void {
    window.print();
  }

  /** Legacy Unassigned Zip: the popup needs the btnUnasszip sub-form permission (legacy 8016 without it). */
  openUnassigned(): void {
    const level = this.unassignedPermission();
    if (level !== 'View' && level !== 'Update') {
      this.error.set(NO_UNASSIGNED_PERMISSION_MESSAGE);
      return;
    }
    this.dialogs
      .open<UnassignedDialogResult, UnassignedDialogData>(UnassignedZipCodesDialogComponent, {
        data: { country: this.country(), canUpdate: level === 'Update' },
        size: 'xl',
        ariaLabel: 'Unassigned Zip Code',
        disableClose: true,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((outcome) => {
        // Legacy: the technician's zip codes are read again unless an Assignment Option is shown.
        if (outcome?.saved && this.technician() && !this.showAssignOption()) this.loadAssigned(this.assigned()?.page ?? 1);
      });
  }

  countryName(): string {
    return this.country() === 'CA' ? 'Canada' : 'USA';
  }

  private saveAssign(technician: TechnicianOption): void {
    if (!this.searchFilter || this.selectedCount() === 0) {
      this.error.set(SELECT_ZIP_CODES_MESSAGE);
      return;
    }
    const body = this.selectAll()
      ? { filter: this.searchFilter, selectAll: true }
      : { filter: { country: this.searchFilter.country }, selectAll: false, zipCodes: [...this.selection().values()] };
    this.run(this.api.assign(technician.employeeId, body), assignedMessage(technician.employeeName), () => this.loadCandidates(this.candidates()?.page ?? 1));
  }

  private saveReassign(technician: TechnicianOption): void {
    const target = this.reassignTo();
    if (!target) {
      this.error.set(SELECT_REASSIGN_TO_MESSAGE);
      return;
    }
    const rowVersion = this.assigned()?.items[0]?.rowVersion;
    if (!rowVersion) {
      this.error.set(cannotReassignMessage(technician.employeeName));
      return;
    }
    this.confirmThen(
      `All zip codes of ${technician.employeeName} will be reassigned to ${target.employeeName}. Do you want to continue?`,
      'Reassign',
      () =>
        this.run(this.api.reassign(technician.employeeId, { newEmployeeId: target.employeeId, rowVersion }), reassignedMessage(technician.employeeName, target.employeeName), undefined, true),
    );
  }

  private confirmThen(message: string, confirmLabel: string, next: () => void): void {
    this.confirmations
      .confirm({ title: 'Zip Code Assignment', message, confirmLabel, tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => next());
  }

  /** Runs a save; on success the technician's zip codes are shown again (legacy GetTechAreaDetails). */
  private run(request: Observable<unknown>, success: string, onConflict?: () => void, clearAction = false): void {
    this.saving.set(true);
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success(success);
          this.selection.set(new Map());
          this.selectAll.set(false);
          this.candidates.set(null);
          this.view.set('assigned');
          if (clearAction) {
            this.action.set('');
            this.reassignTo.set(null);
          }
          this.loadAssigned(1);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.code === ProblemCodes.concurrencyConflict) {
            this.error.set(CONCURRENCY_MESSAGE);
            if (onConflict) onConflict();
            else this.loadAssigned(this.assigned()?.page ?? 1, true);
            return;
          }
          const messages = Object.values(problem.errors ?? {}).flat();
          this.error.set(messages.length ? messages.join(' ') : problemMessage(problem, 'The zip codes could not be saved.'));
        },
      });
  }

  private currentFilter(): ZipCodeFilter {
    return buildFilter(this.country(), this.assignOption(), this.selectedStates(), this.selectedValues(), this.zipFrom(), this.zipThru());
  }

  /** The Options, lists and Retrieve grid of a new technician, country or option (legacy ClearList and EnableDisableControl). */
  private startOver(): void {
    this.action.set('');
    this.assignOption.set('state');
    this.reassignTo.set(null);
    this.clearLists();
    this.searchFilter = null;
    this.candidates.set(null);
    this.candidateSort.set(null);
    this.selection.set(new Map());
    this.selectAll.set(false);
    this.view.set('assigned');
    this.error.set(null);
  }

  private clearLists(): void {
    this.selectedStates.set([]);
    this.selectedValues.set([]);
    this.values.set([]);
    this.valueFilter.set('');
    this.zipFrom.set('');
    this.zipThru.set('');
  }

  private loadStates(): void {
    const country = this.country();
    this.states.set([]);
    this.api
      .states(country)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (states) => {
          if (this.country() === country) this.states.set(states);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The states could not be loaded.')),
      });
  }

  private loadValues(state: string): void {
    const option = this.assignOption();
    const country = this.country();
    const request = option === 'areaCode' ? this.api.areaCodes(country, state) : option === 'county' ? this.api.counties(state) : this.api.cities(country, state);
    this.valuesLoading.set(true);
    request
      .pipe(
        finalize(() => this.valuesLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (values) => {
          if (this.selectedStates()[0] === state && this.assignOption() === option) this.values.set(values);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), `The ${valueCaption(option, country)} list could not be loaded.`)),
      });
  }

  private loadAssigned(page: number, keepError = false): void {
    const technician = this.technician();
    if (!technician) return;
    const sort = this.assignedSort();
    if (!keepError) this.error.set(null);
    this.loading.set(true);
    this.api
      .assigned(technician.employeeId, this.country(), { sort: sort?.key as ZipSortKey | undefined, descending: sort?.direction === 'desc', page, pageSize: this.pageSize() })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          if (this.technician()?.employeeId === technician.employeeId) this.assigned.set(result);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The zip codes of the technician could not be loaded.')),
      });
  }

  private loadCandidates(page: number, first = false): void {
    if (!this.searchFilter) return;
    const sort = this.candidateSort();
    this.loading.set(true);
    this.api
      .search({ filter: this.searchFilter, sort: sort?.key as ZipSortKey | undefined, descending: sort?.direction === 'desc', page, pageSize: this.pageSize() })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          if (first && result.totalCount === 0) {
            this.error.set(NO_ZIP_CODES_FOUND_MESSAGE);
            return;
          }
          this.candidates.set(result);
          this.view.set('candidates');
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          const messages = Object.values(problem.errors ?? {}).flat();
          this.error.set(messages.length ? messages.join(' ') : problemMessage(problem, 'The zip codes could not be retrieved.'));
        },
      });
  }
}
