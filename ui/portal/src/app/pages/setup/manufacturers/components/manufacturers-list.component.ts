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
import {
  ManufacturerDialogMode,
  ManufacturerFormDialogComponent,
  ManufacturerFormDialogData,
  ManufacturerFormDialogResult,
} from './manufacturer-form-dialog.component';
import { ManufacturersApiService } from '../services/manufacturers-api.service';
import { MANUFACTURER_DISPLAY_FIELDS, MANUFACTURER_MENU, ManufacturerDto } from '../models/manufacturers.models';

/** What the list shows, kept in the page URL (?page=2&size=50&q=tcl&sort=-manufName&all=1). */
export interface ManufacturerListState {
  page: number;
  pageSize: number;
  search: string;
  sortBy: string | null;
  desc: boolean;
  includeInactive: boolean;
}

const BASE_COLUMNS: DataTableColumn[] = [
  { key: 'manufId', label: 'Manuf ID', kind: 'integer' },
  { key: 'manufName', label: 'Manuf Long Name' },
  { key: 'manufShortName', label: 'Manuf Short Name' },
  { key: 'manufCity', label: 'City' },
  { key: 'manufState', label: 'State' },
  { key: 'manufCountry', label: 'Country' },
  { key: 'manufPhoneNum', label: 'Phone' },
  { key: 'glManufCd', label: 'GL Manuf Code' },
  { key: 'activeInd', label: 'Active', kind: 'flag' },
  { key: 'lastUpdateUserName', label: 'Last Updated By' },
  { key: 'lastUpdateDt', label: 'Last Updated', kind: 'dateTime' },
];

export const MANUFACTURER_COLUMNS: DataTableColumn[] = BASE_COLUMNS.map((column) => ({
  ...column,
  sortable: !(MANUFACTURER_DISPLAY_FIELDS as readonly string[]).includes(column.key),
}));

export function readManufacturerListState(params: ParamMap): ManufacturerListState {
  const page = Number(params.get('page'));
  const size = Number(params.get('size'));
  const sort = params.get('sort') ?? '';
  const desc = sort.startsWith('-');
  const sortName = desc ? sort.substring(1) : sort;
  const sortable = MANUFACTURER_COLUMNS.some((column) => column.key === sortName && column.sortable);
  return {
    page: Number.isInteger(page) && page > 0 ? page : 1,
    pageSize: PAGE_SIZE_OPTIONS.includes(size) ? size : DEFAULT_PAGE_SIZE,
    search: (params.get('q') ?? '').slice(0, 200),
    sortBy: sortable ? sortName : null,
    desc: sortable && desc,
    includeInactive: params.get('all') === '1',
  };
}

export function toManufacturerQueryParams(state: ManufacturerListState): Params {
  return {
    page: state.page > 1 ? state.page : null,
    size: state.pageSize !== DEFAULT_PAGE_SIZE ? state.pageSize : null,
    q: state.search || null,
    sort: state.sortBy ? (state.desc ? '-' : '') + state.sortBy : null,
    all: state.includeInactive ? '1' : null,
  };
}

/** Legacy search: a number finds one Manuf ID; text searches the names (and the other text columns). */
export function manufacturerIdOf(search: string): number | undefined {
  return /^\d{1,9}$/.test(search.trim()) ? Number(search.trim()) : undefined;
}

type ListResult = { ok: true; page: PagedResult<ManufacturerDto> } | { ok: false; message: string };

/** Maintain > Manufacturers: the list with its add/edit dialog. No delete (legacy deactivates). */
@Component({
  selector: 'app-manufacturers-list',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, PaginationComponent, RowActionsMenuComponent, SwitchComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './manufacturers-list.component.html',
})
export class ManufacturersListComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(ManufacturersApiService);
  private readonly deactivation = inject(RecordDeactivationService);
  private readonly dialogs = inject(DialogService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh$ = new Subject<void>();
  private readonly search$ = new Subject<string>();

  readonly title = 'Manufacturers';
  readonly columns = MANUFACTURER_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly state = signal<ManufacturerListState>(readManufacturerListState(this.route.snapshot.queryParamMap));
  readonly result = signal<PagedResult<ManufacturerDto> | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly searchText = signal(this.state().search);
  readonly canUpdate = signal(false);
  readonly rows = computed(() => (this.result()?.items ?? []) as unknown as Record<string, unknown>[]);
  readonly sort = computed<DataTableSort | null>(() => {
    const state = this.state();
    return state.sortBy ? { key: state.sortBy, direction: state.desc ? 'desc' : 'asc' } : null;
  });
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('manufacturers'));
  readonly rowKey = (row: Record<string, unknown>): string => String(row['manufId']);
  readonly rowClass = (row: Record<string, unknown>): string => (row['activeInd'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(MANUFACTURER_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));

    combineLatest([this.route.queryParamMap, this.refresh$.pipe(startWith(undefined))])
      .pipe(
        map(([params]) => readManufacturerListState(params)),
        switchMap((state) => {
          this.state.set(state);
          this.searchText.set(state.search);
          this.loading.set(true);
          this.error.set(null);
          const manufId = manufacturerIdOf(state.search);
          return this.api
            .list({
              page: state.page,
              pageSize: state.pageSize,
              search: manufId === undefined ? state.search || undefined : undefined,
              manufId,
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
                    ? 'The manufacturers could not be loaded.'
                    : problemMessage(problem, 'The manufacturers could not be loaded.');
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

  actionsFor(row: Record<string, unknown>): RowActionItem[] {
    const items: RowActionItem[] = [{ id: 'open', label: this.canUpdate() ? 'Edit' : 'View', icon: this.canUpdate() ? 'edit' : 'view', testId: 'row-open' }];
    if (this.canUpdate() && isActiveFlag(row['activeInd'])) items.push(DEACTIVATE_ACTION);
    return items;
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    if (id === 'open') this.openForm(this.canUpdate() ? 'edit' : 'view', Number(row['manufId']));
    else if (id === 'deactivate') this.deactivate(Number(row['manufId']), String(row['manufName'] ?? ''));
  }

  private deactivate(manufId: number, name: string): void {
    this.deactivation
      .deactivate({
        name: `Manufacturer ${name}`.trim(),
        load: () => this.api.get(manufId),
        save: (record) => this.api.update(manufId, inactiveCopy(record, 'activeInd')),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.refresh());
  }

  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  private openForm(mode: ManufacturerDialogMode, manufId?: number): void {
    this.dialogs
      .open<ManufacturerFormDialogResult, ManufacturerFormDialogData>(ManufacturerFormDialogComponent, {
        data: { mode, manufId },
        size: 'xl',
        ariaLabel: mode === 'create' ? 'Add Manufacturer' : mode === 'edit' ? 'Edit Manufacturer' : 'View Manufacturer',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.refresh();
      });
  }

  private updateState(change: Partial<ManufacturerListState>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toManufacturerQueryParams({ ...this.state(), ...change }),
      replaceUrl: change.search !== undefined && change.search !== this.state().search,
    });
  }
}
