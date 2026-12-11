import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap, Params, Router } from '@angular/router';
import { Subject, catchError, combineLatest, debounceTime, distinctUntilChanged, filter, map, of, startWith, switchMap } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { DialogService } from '../../../../core/services/dialog.service';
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
import { DEACTIVATE_ACTION, RecordDeactivationService, inactiveCopy, isActiveFlag } from '../../state/record-deactivation';
import { digitsOnly, personName } from '../rules/truck-form.rules';
import { TruckDialogMode, TruckFormDialogComponent, TruckFormDialogData, TruckFormDialogResult } from './truck-form-dialog.component';
import { TruckHistoryDialogComponent, TruckHistoryDialogData } from './truck-history-dialog.component';
import { TruckMaintenanceDialogComponent, TruckMaintenanceDialogData } from './truck-maintenance-dialog.component';
import { TrucksApiService } from '../services/trucks-api.service';
import { DEFAULT_TRUCK_SEARCH, TRUCK_MENU, TRUCK_SEARCH_MODES, TruckDto, TruckOptions, TruckSearchBy } from '../models/trucks.models';

/** What the list shows, kept in the page URL (?page=2&size=50&by=vin&q=1GC&sort=-vin&all=1). */
export interface TruckListState {
  page: number;
  pageSize: number;
  searchBy: TruckSearchBy;
  search: string;
  sortBy: string | null;
  desc: boolean;
  includeInactive: boolean;
}

/** The list columns; every one can be sorted on the server. */
export const TRUCK_COLUMNS: DataTableColumn[] = [
  { key: 'truckId', label: 'Truck ID', kind: 'integer', sortable: true },
  { key: 'assignedTruckNumber', label: 'Assigned Truck Num', kind: 'integer', sortable: true },
  { key: 'vin', label: 'VIN', sortable: true },
  { key: 'year', label: 'Year', kind: 'integer', sortable: true },
  { key: 'make', label: 'Make', sortable: true },
  { key: 'model', label: 'Model', sortable: true },
  { key: 'licensePlateNumber', label: 'Lic Plate', sortable: true },
  { key: 'mileage', label: 'Mileage', kind: 'integer', sortable: true },
  { key: 'assignedEmployeeName', label: 'Assigned To', sortable: true },
  { key: 'gpsEnabled', label: 'GPS Enabled?', kind: 'boolean', sortable: true },
  { key: 'activeIndicator', label: 'Active', kind: 'flag', sortable: true },
  { key: 'lastUpdateDate', label: 'Last Updated', kind: 'dateTime', sortable: true },
];

function searchMode(value: string | null): (typeof TRUCK_SEARCH_MODES)[number] {
  return TRUCK_SEARCH_MODES.find((mode) => mode.value === value) ?? TRUCK_SEARCH_MODES[0];
}

/** The search text of a mode: digits only for Employee ID and Assigned Truck Num, at most the legacy length. */
export function cleanSearch(searchBy: TruckSearchBy, text: string): string {
  const mode = searchMode(searchBy);
  return (mode.numeric ? digitsOnly(text) : text).slice(0, mode.maxLength);
}

export function readTruckListState(params: ParamMap): TruckListState {
  const page = Number(params.get('page'));
  const size = Number(params.get('size'));
  const sort = params.get('sort') ?? '';
  const desc = sort.startsWith('-');
  const sortName = desc ? sort.substring(1) : sort;
  const sortable = TRUCK_COLUMNS.some((column) => column.key === sortName && column.sortable);
  const searchBy = searchMode(params.get('by') ?? DEFAULT_TRUCK_SEARCH).value;
  return {
    page: Number.isInteger(page) && page > 0 ? page : 1,
    pageSize: PAGE_SIZE_OPTIONS.includes(size) ? size : DEFAULT_PAGE_SIZE,
    searchBy,
    search: cleanSearch(searchBy, (params.get('q') ?? '').trim()),
    sortBy: sortable ? sortName : null,
    desc: sortable && desc,
    includeInactive: params.get('all') === '1',
  };
}

export function toTruckQueryParams(state: TruckListState): Params {
  return {
    page: state.page > 1 ? state.page : null,
    size: state.pageSize !== DEFAULT_PAGE_SIZE ? state.pageSize : null,
    by: state.searchBy !== DEFAULT_TRUCK_SEARCH ? state.searchBy : null,
    q: state.search || null,
    sort: state.sortBy ? (state.desc ? '-' : '') + state.sortBy : null,
    all: state.includeInactive ? '1' : null,
  };
}

type ListResult = { ok: true; page: PagedResult<TruckDto> } | { ok: false; message: string };

const NO_OPTIONS: TruckOptions = { maintenancePermission: 'None' };

/**
 * Maintain > Trucks (legacy Trucks\Trucks.cs): the trucks with the legacy Search By modes (Employee ID, Employee Last
 * Name, Assigned Truck Num, VIN), the add/edit popup and the Truck Maintenance and History popups. No delete.
 */
@Component({
  selector: 'app-trucks-list',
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
  templateUrl: './trucks-list.component.html',
})
export class TrucksListComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(TrucksApiService);
  private readonly deactivation = inject(RecordDeactivationService);
  private readonly dialogs = inject(DialogService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh$ = new Subject<void>();
  private readonly search$ = new Subject<string>();

  readonly title = 'Trucks';
  readonly columns = TRUCK_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly searchModes = TRUCK_SEARCH_MODES.map((mode) => ({ value: mode.value, label: mode.label }));
  readonly state = signal<TruckListState>(readTruckListState(this.route.snapshot.queryParamMap));
  readonly result = signal<PagedResult<TruckDto> | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly searchText = signal(this.state().search);
  readonly canUpdate = signal(false);
  readonly options = signal<TruckOptions>(NO_OPTIONS);
  readonly mode = computed(() => searchMode(this.state().searchBy));
  readonly rows = computed(() =>
    (this.result()?.items ?? []).map(
      (truck) => ({ ...truck, assignedEmployeeName: personName(truck.assignedEmployeeLastName, truck.assignedEmployeeFirstName) }) as unknown as Record<string, unknown>,
    ),
  );
  readonly sort = computed<DataTableSort | null>(() => {
    const state = this.state();
    return state.sortBy ? { key: state.sortBy, direction: state.desc ? 'desc' : 'asc' } : null;
  });
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('trucks'));
  readonly rowKey = (row: Record<string, unknown>): string => String(row['truckId']);
  readonly rowClass = (row: Record<string, unknown>): string => (row['activeIndicator'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(TRUCK_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));

    this.api
      .options()
      .pipe(
        catchError(() => of(NO_OPTIONS)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((options) => this.options.set(options));

    combineLatest([this.route.queryParamMap, this.refresh$.pipe(startWith(undefined))])
      .pipe(
        map(([params]) => readTruckListState(params)),
        switchMap((state) => {
          this.state.set(state);
          this.searchText.set(state.search);
          this.loading.set(true);
          this.error.set(null);
          return this.api
            .list({
              page: state.page,
              pageSize: state.pageSize,
              searchBy: state.search ? state.searchBy : undefined,
              search: state.search || undefined,
              sortBy: state.sortBy ?? undefined,
              desc: state.sortBy ? state.desc : undefined,
              activeOnly: state.includeInactive ? undefined : true,
            })
            .pipe(
              map((page): ListResult => ({ ok: true, page })),
              catchError((error: unknown) => {
                const problem = toApiProblem(error);
                const message =
                  problem.status === 0 || problem.status >= 500 || problem.status === 403
                    ? 'The trucks could not be loaded.'
                    : problemMessage(problem, 'The trucks could not be loaded.');
                return of<ListResult>({ ok: false, message });
              }),
            );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        this.loading.set(false);
        if (result.ok) {
          this.result.set(result.page);
        } else {
          this.result.set(null);
          this.error.set(result.message);
        }
      });

    this.search$
      .pipe(
        debounceTime(300),
        map((text) => text.trim()),
        distinctUntilChanged(),
        filter((text) => text !== this.state().search),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((search) => this.updateState({ search, page: 1 }));
  }

  /** Employee ID and Assigned Truck Num take digits only (legacy txtSearch_KeyPress). */
  onSearch(event: Event): void {
    const input = event.target as HTMLInputElement;
    const text = cleanSearch(this.state().searchBy, input.value);
    if (text !== input.value) input.value = text;
    this.searchText.set(text);
    this.search$.next(text);
  }

  /** Changing the Search By mode clears the search text (legacy SearchByComboSelectedIndexChanged). */
  onSearchByChange(value: string): void {
    const searchBy = searchMode(value).value;
    if (searchBy === this.state().searchBy) return;
    this.searchText.set('');
    this.updateState({ searchBy, search: '', page: 1 });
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
    this.updateState({ includeInactive: !activeOnly, page: 1 });
  }

  refresh(): void {
    this.refresh$.next();
  }

  /** Legacy buttons: Truck Maintenance follows its sub-form permission; History is always there. */
  actionsFor(row: Record<string, unknown>): RowActionItem[] {
    const items: RowActionItem[] = [
      { id: 'open', label: this.canUpdate() ? 'Edit' : 'View', icon: this.canUpdate() ? 'edit' : 'view', testId: 'row-open' },
    ];
    if (this.options().maintenancePermission !== 'None') {
      items.push({ id: 'maintenance', label: 'Truck Maintenance', icon: 'view', testId: 'row-maintenance' });
    }
    items.push({ id: 'history', label: 'History', icon: 'view', testId: 'row-history' });
    if (this.canUpdate() && isActiveFlag(row['activeIndicator'])) items.push(DEACTIVATE_ACTION);
    return items;
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    const truckId = Number(row['truckId']);
    const truckNumber = row['assignedTruckNumber'] ? Number(row['assignedTruckNumber']) : null;
    if (id === 'open') this.openForm(this.canUpdate() ? 'edit' : 'view', truckId);
    else if (id === 'maintenance') this.openMaintenance(truckId, truckNumber);
    else if (id === 'history') this.openHistory(truckId, truckNumber);
    else if (id === 'deactivate') this.deactivate(truckId, String(row['vin'] ?? ''));
  }

  private deactivate(truckId: number, vin: string): void {
    this.deactivation
      .deactivate({
        name: `Truck ${vin || truckId}`,
        load: () => this.api.get(truckId),
        save: (record) => this.api.update(truckId, inactiveCopy(record, 'activeIndicator')),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.refresh());
  }

  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  openMaintenance(truckId: number, truckNumber: number | null): void {
    if (this.options().maintenancePermission === 'None') return;
    this.dialogs.open<void, TruckMaintenanceDialogData>(TruckMaintenanceDialogComponent, {
      data: { truckId, truckNumber, permission: this.options().maintenancePermission },
      size: 'xl',
      ariaLabel: 'Truck Maintenance',
    });
  }

  openHistory(truckId: number, truckNumber: number | null): void {
    this.dialogs.open<void, TruckHistoryDialogData>(TruckHistoryDialogComponent, {
      data: { truckId, truckNumber },
      size: 'xl',
      ariaLabel: 'Truck History',
    });
  }

  private openForm(mode: TruckDialogMode, truckId?: number): void {
    this.dialogs
      .open<TruckFormDialogResult, TruckFormDialogData>(TruckFormDialogComponent, {
        data: { mode, truckId, maintenancePermission: this.options().maintenancePermission },
        size: 'xl',
        ariaLabel: mode === 'create' ? 'New Truck' : mode === 'edit' ? 'Edit Truck' : 'View Truck',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.refresh();
      });
  }

  private updateState(change: Partial<TruckListState>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toTruckQueryParams({ ...this.state(), ...change }),
      replaceUrl: change.search !== undefined && change.search !== this.state().search,
    });
  }
}
