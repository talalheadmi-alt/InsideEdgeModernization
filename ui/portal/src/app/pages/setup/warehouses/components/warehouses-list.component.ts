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
import { SwitchComponent } from '../../../../shared/components/ui/switch/switch.component';
import { DEFAULT_PAGE_SIZE, PAGE_SIZE_OPTIONS } from '../../state/setup-list-state';
import { DEACTIVATE_ACTION, RecordDeactivationService, inactiveCopy, isActiveFlag } from '../../state/record-deactivation';
import { SubWarehousesDialogComponent, SubWarehousesDialogData } from './sub-warehouses-dialog.component';
import {
  WarehouseDialogMode,
  WarehouseFormDialogComponent,
  WarehouseFormDialogData,
  WarehouseFormDialogResult,
} from './warehouse-form-dialog.component';
import { WarehousesApiService } from '../services/warehouses-api.service';
import { WAREHOUSE_DISPLAY_FIELDS, WAREHOUSE_MENU, WarehouseDto } from '../models/warehouses.models';

/** What the list shows, kept in the page URL (?page=2&size=50&q=abc&sort=-whseDesc&all=1). */
export interface WarehouseListState {
  page: number;
  pageSize: number;
  search: string;
  sortBy: string | null;
  desc: boolean;
  /** True shows inactive warehouses too ("Active only" is off). */
  includeInactive: boolean;
}

const BASE_COLUMNS: DataTableColumn[] = [
  { key: 'whseId', label: 'Warehouse ID', kind: 'integer' },
  { key: 'whseDesc', label: 'Warehouse Description' },
  { key: 'whseLocation', label: 'Location' },
  { key: 'whseCity', label: 'City' },
  { key: 'whseState', label: 'State' },
  { key: 'whseCountry', label: 'Country' },
  { key: 'whsePhoneNum', label: 'Phone' },
  { key: 'employeeName', label: 'Employee' },
  { key: 'parentWhseDesc', label: 'Parent Warehouse' },
  { key: 'testroomInd', label: 'Test Room', kind: 'flag' },
  { key: 'depotInd', label: 'Depot', kind: 'flag' },
  { key: 'activeInd', label: 'Active', kind: 'flag' },
  { key: 'lastUpdateUserName', label: 'Last Updated By' },
  { key: 'lastUpdateDt', label: 'Last Updated', kind: 'dateTime' },
];

export const WAREHOUSE_COLUMNS: DataTableColumn[] = BASE_COLUMNS.map((column) => ({
  ...column,
  sortable: !(WAREHOUSE_DISPLAY_FIELDS as readonly string[]).includes(column.key),
}));

export function readWarehouseListState(params: ParamMap): WarehouseListState {
  const page = Number(params.get('page'));
  const size = Number(params.get('size'));
  const sort = params.get('sort') ?? '';
  const desc = sort.startsWith('-');
  const sortName = desc ? sort.substring(1) : sort;
  const sortable = WAREHOUSE_COLUMNS.some((column) => column.key === sortName && column.sortable);
  return {
    page: Number.isInteger(page) && page > 0 ? page : 1,
    pageSize: PAGE_SIZE_OPTIONS.includes(size) ? size : DEFAULT_PAGE_SIZE,
    search: (params.get('q') ?? '').slice(0, 200),
    sortBy: sortable ? sortName : null,
    desc: sortable && desc,
    includeInactive: params.get('all') === '1',
  };
}

export function toWarehouseQueryParams(state: WarehouseListState): Params {
  return {
    page: state.page > 1 ? state.page : null,
    size: state.pageSize !== DEFAULT_PAGE_SIZE ? state.pageSize : null,
    q: state.search || null,
    sort: state.sortBy ? (state.desc ? '-' : '') + state.sortBy : null,
    all: state.includeInactive ? '1' : null,
  };
}

type ListResult = { ok: true; page: PagedResult<WarehouseDto> } | { ok: false; message: string };

/** Setup > Warehouse: the list of warehouses with its add/edit and sub-warehouses dialogs. */
@Component({
  selector: 'app-warehouses-list',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, PaginationComponent, RowActionsMenuComponent, SwitchComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './warehouses-list.component.html',
})
export class WarehousesListComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(WarehousesApiService);
  private readonly deactivation = inject(RecordDeactivationService);
  private readonly dialogs = inject(DialogService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh$ = new Subject<void>();
  private readonly search$ = new Subject<string>();

  readonly title = 'Warehouses';
  readonly columns = WAREHOUSE_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly state = signal<WarehouseListState>(readWarehouseListState(this.route.snapshot.queryParamMap));
  readonly result = signal<PagedResult<WarehouseDto> | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly searchText = signal(this.state().search);
  /** True when the user has Update on the Warehouse menu; without it the dialog opens read-only. */
  readonly canUpdate = signal(false);

  /** The data table works with plain records. */
  readonly rows = computed(() => (this.result()?.items ?? []) as unknown as Record<string, unknown>[]);
  readonly sort = computed<DataTableSort | null>(() => {
    const state = this.state();
    return state.sortBy ? { key: state.sortBy, direction: state.desc ? 'desc' : 'asc' } : null;
  });
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('warehouses'));

  readonly rowKey = (row: Record<string, unknown>): string => String(row['whseId']);
  readonly rowClass = (row: Record<string, unknown>): string => (row['activeInd'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(WAREHOUSE_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));

    combineLatest([this.route.queryParamMap, this.refresh$.pipe(startWith(undefined))])
      .pipe(
        map(([params]) => readWarehouseListState(params)),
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
                    ? 'The warehouses could not be loaded.'
                    : problemMessage(problem, 'The warehouses could not be loaded.');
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

  /** Legacy rule: sub warehouses can be listed only for a warehouse that has no parent and no employee. */
  hasSubWarehouses(row: Record<string, unknown>): boolean {
    return row['parentWhseId'] == null && row['empId'] == null;
  }

  actionsFor(row: Record<string, unknown>): RowActionItem[] {
    return [
      { id: 'open', label: this.canUpdate() ? 'Edit' : 'View', icon: this.canUpdate() ? 'edit' : 'view', testId: 'row-open' },
      { id: 'sub', label: 'View Sub Warehouses', icon: 'view', testId: 'row-sub', disabled: !this.hasSubWarehouses(row) },
      ...(this.canUpdate() && isActiveFlag(row['activeInd']) ? [DEACTIVATE_ACTION] : []),
    ];
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    if (id === 'open') this.openForm(this.canUpdate() ? 'edit' : 'view', Number(row['whseId']));
    else if (id === 'sub' && this.hasSubWarehouses(row)) this.openSubWarehouses(row);
    else if (id === 'deactivate') this.deactivate(Number(row['whseId']), String(row['whseDesc'] ?? ''));
  }

  private deactivate(whseId: number, whseDesc: string): void {
    this.deactivation
      .deactivate({
        name: `Warehouse ${whseDesc}`.trim(),
        load: () => this.api.get(whseId),
        save: (record) => this.api.update(whseId, inactiveCopy(record, 'activeInd')),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.refresh());
  }

  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  private openForm(mode: WarehouseDialogMode, whseId?: number): void {
    this.dialogs
      .open<WarehouseFormDialogResult, WarehouseFormDialogData>(WarehouseFormDialogComponent, {
        data: { mode, whseId },
        size: 'xl',
        ariaLabel: mode === 'create' ? 'Add Warehouse' : mode === 'edit' ? 'Edit Warehouse' : 'View Warehouse',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.refresh();
      });
  }

  private openSubWarehouses(row: Record<string, unknown>): void {
    this.dialogs.open<void, SubWarehousesDialogData>(SubWarehousesDialogComponent, {
      data: { whseId: Number(row['whseId']), whseDesc: String(row['whseDesc'] ?? '') },
      size: 'lg',
      ariaLabel: 'Sub Warehouses',
    });
  }

  private updateState(change: Partial<WarehouseListState>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toWarehouseQueryParams({ ...this.state(), ...change }),
      replaceUrl: change.search !== undefined && change.search !== this.state().search,
    });
  }
}
