import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap, Params, Router } from '@angular/router';
import { Subject, catchError, combineLatest, debounceTime, distinctUntilChanged, filter, map, of, startWith, switchMap } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { PagedResult } from '../../../../core/setup/setup.models';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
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
import {
  WarehouseBinDialogMode,
  WarehouseBinFormDialogComponent,
  WarehouseBinFormDialogData,
  WarehouseBinFormDialogResult,
} from './warehouse-bin-form-dialog.component';
import { WarehouseBinsApiService } from '../services/warehouse-bins-api.service';
import { WAREHOUSE_BIN_DEFAULT_SORT, WAREHOUSE_BIN_MENU, WarehouseLookup, WhseBinDto, WhseBinKey } from '../models/warehouse-bins.models';

/** Value of the "All" option of the filter dropdowns. */
export const ALL = 'ALL';

/** What the list shows, kept in the page URL (?whse=1&rack=A&page=2&size=50&q=abc&sort=-rack&all=1). */
export interface WarehouseBinListState {
  page: number;
  pageSize: number;
  search: string;
  sortBy: string | null;
  desc: boolean;
  /** True shows inactive bins too ("Active only" is off). */
  includeInactive: boolean;
  whseId: number | null;
  rack: string | null;
}

const BASE_COLUMNS: DataTableColumn[] = [
  { key: 'whseId', label: 'Warehouse Id', kind: 'integer' },
  { key: 'rack', label: 'Rack' },
  { key: 'upright', label: 'Upright', kind: 'integer' },
  { key: 'shelf', label: 'Shelf' },
  { key: 'comments', label: 'Comments' },
  { key: 'activeInd', label: 'Active', kind: 'flag' },
  { key: 'lastUpdateUserName', label: 'Last Updated By' },
  { key: 'lastUpdateDt', label: 'Last Updated', kind: 'dateTime' },
];

/** lastUpdateUserName is a display field: the API cannot sort it. */
export const WAREHOUSE_BIN_COLUMNS: DataTableColumn[] = BASE_COLUMNS.map((column) => ({ ...column, sortable: column.key !== 'lastUpdateUserName' }));

export function readWarehouseBinListState(params: ParamMap): WarehouseBinListState {
  const page = Number(params.get('page'));
  const size = Number(params.get('size'));
  const whse = Number(params.get('whse'));
  const sort = params.get('sort') ?? '';
  const desc = sort.startsWith('-');
  const sortName = desc ? sort.substring(1) : sort;
  const sortable = WAREHOUSE_BIN_COLUMNS.some((column) => column.key === sortName && column.sortable);
  return {
    page: Number.isInteger(page) && page > 0 ? page : 1,
    pageSize: PAGE_SIZE_OPTIONS.includes(size) ? size : DEFAULT_PAGE_SIZE,
    search: (params.get('q') ?? '').slice(0, 200),
    sortBy: sortable ? sortName : null,
    desc: sortable && desc,
    includeInactive: params.get('all') === '1',
    whseId: Number.isInteger(whse) && whse > 0 ? whse : null,
    rack: params.get('rack')?.trim() ? params.get('rack')!.trim() : null,
  };
}

export function toWarehouseBinQueryParams(state: WarehouseBinListState): Params {
  return {
    page: state.page > 1 ? state.page : null,
    size: state.pageSize !== DEFAULT_PAGE_SIZE ? state.pageSize : null,
    q: state.search || null,
    sort: state.sortBy ? (state.desc ? '-' : '') + state.sortBy : null,
    all: state.includeInactive ? '1' : null,
    whse: state.whseId,
    rack: state.rack,
  };
}

type ListResult = { ok: true; page: PagedResult<WhseBinDto> } | { ok: false; message: string };

/** Setup > Warehouse Bin Locations: filter by warehouse and rack, add and edit bins. */
@Component({
  selector: 'app-warehouse-bins-list',
  imports: [
    AlertComponent,
    ButtonComponent,
    DataTableComponent,
    FormFieldComponent,
    InputDirective,
    PageBreadcrumbComponent,
    PaginationComponent,
    RowActionsMenuComponent,
    SelectFieldComponent,
    SwitchComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './warehouse-bins-list.component.html',
})
export class WarehouseBinsListComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(WarehouseBinsApiService);
  private readonly deactivation = inject(RecordDeactivationService);
  private readonly dialogs = inject(DialogService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh$ = new Subject<void>();
  private readonly search$ = new Subject<string>();

  readonly title = 'Warehouse Bin Locations';
  readonly columns = WAREHOUSE_BIN_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly state = signal<WarehouseBinListState>(readWarehouseBinListState(this.route.snapshot.queryParamMap));
  readonly result = signal<PagedResult<WhseBinDto> | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly searchText = signal(this.state().search);
  /** True when the user has Update on the WareHouse Bin menu; without it the dialog opens read-only. */
  readonly canUpdate = signal(false);
  readonly warehouses = signal<WarehouseLookup[]>([]);
  readonly racks = signal<string[]>([]);

  /** The data table works with plain records. */
  readonly rows = computed(() => (this.result()?.items ?? []) as unknown as Record<string, unknown>[]);
  readonly sort = computed<DataTableSort>(() => {
    const state = this.state();
    return { key: state.sortBy ?? WAREHOUSE_BIN_DEFAULT_SORT, direction: state.sortBy && state.desc ? 'desc' : 'asc' };
  });
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('warehouse-bins'));
  readonly warehouseOptions = computed(() => [
    { value: ALL, label: 'All warehouses' },
    ...this.warehouses().map((w) => ({ value: String(w.whseId), label: `${w.whseId} - ${w.whseDesc}` })),
  ]);
  readonly rackOptions = computed(() => [{ value: ALL, label: 'All racks' }, ...this.racks().map((rack) => ({ value: rack, label: rack }))]);

  readonly rowKey = (row: Record<string, unknown>): string => `${row['whseId']}|${row['rack']}|${row['upright']}|${row['shelf']}`;
  readonly rowClass = (row: Record<string, unknown>): string => (row['activeInd'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(WAREHOUSE_BIN_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));
    this.api.warehouses().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (rows) => this.warehouses.set(rows), error: () => undefined });
    this.api.racks().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (rows) => this.racks.set(rows), error: () => undefined });

    combineLatest([this.route.queryParamMap, this.refresh$.pipe(startWith(undefined))])
      .pipe(
        map(([params]) => readWarehouseBinListState(params)),
        switchMap((state) => {
          this.state.set(state);
          this.searchText.set(state.search);
          this.loading.set(true);
          this.error.set(null);
          return this.api
            .list({
              page: state.page,
              pageSize: state.pageSize,
              search: state.search || undefined,
              sortBy: state.sortBy ?? WAREHOUSE_BIN_DEFAULT_SORT,
              desc: state.sortBy ? state.desc : undefined,
              activeOnly: state.includeInactive ? undefined : true,
              whseId: state.whseId ?? undefined,
              rack: state.rack ?? undefined,
            })
            .pipe(
              map((page): ListResult => ({ ok: true, page })),
              catchError((error: unknown) => {
                const problem = toApiProblem(error);
                const message =
                  problem.status === 0 || problem.status >= 500 || problem.status === 403
                    ? 'The bin locations could not be loaded.'
                    : problemMessage(problem, 'The bin locations could not be loaded.');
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
          if (!result.page.items.length && result.page.totalCount > 0 && result.page.page > 1) {
            this.updateState({ page: Math.max(1, Math.ceil(result.page.totalCount / result.page.pageSize)) });
          }
        } else {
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

  onSearch(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.searchText.set(text);
    this.search$.next(text);
  }

  onWarehouseChange(value: string): void {
    this.updateState({ whseId: value === ALL ? null : Number(value), page: 1 });
  }

  onRackChange(value: string): void {
    this.updateState({ rack: value === ALL ? null : value, page: 1 });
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

  actionsFor(row: Record<string, unknown>): RowActionItem[] {
    const items: RowActionItem[] = [{ id: 'open', label: this.canUpdate() ? 'Edit' : 'View', icon: this.canUpdate() ? 'edit' : 'view', testId: 'row-open' }];
    if (this.canUpdate() && isActiveFlag(row['activeInd'])) items.push(DEACTIVATE_ACTION);
    return items;
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    const key: WhseBinKey = {
      whseId: Number(row['whseId']),
      rack: String(row['rack']),
      upright: Number(row['upright']),
      shelf: String(row['shelf']),
    };
    if (id === 'open') this.openForm(this.canUpdate() ? 'edit' : 'view', key);
    else if (id === 'deactivate') this.deactivate(key);
  }

  private deactivate(key: WhseBinKey): void {
    this.deactivation
      .deactivate({
        name: `Bin ${key.rack}-${key.upright}-${key.shelf}`,
        load: () => this.api.get(key),
        save: (record) => this.api.update(key, inactiveCopy(record, 'activeInd')),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.refresh());
  }

  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  private openForm(mode: WarehouseBinDialogMode, key?: WarehouseBinFormDialogData['key']): void {
    this.dialogs
      .open<WarehouseBinFormDialogResult, WarehouseBinFormDialogData>(WarehouseBinFormDialogComponent, {
        data: { mode, key },
        size: 'lg',
        ariaLabel: mode === 'create' ? 'Add Warehouse Bin Location' : mode === 'edit' ? 'Edit Warehouse Bin Location' : 'View Warehouse Bin Location',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.refresh();
      });
  }

  private updateState(change: Partial<WarehouseBinListState>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toWarehouseBinQueryParams({ ...this.state(), ...change }),
      replaceUrl: change.search !== undefined && change.search !== this.state().search,
    });
  }
}
