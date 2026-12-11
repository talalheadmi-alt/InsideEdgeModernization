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
import { DataTableCellDirective, DataTableColumn, DataTableComponent, DataTableSort } from '../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { PaginationComponent } from '../../../../shared/components/ui/pagination/pagination.component';
import { RowActionItem, RowActionsMenuComponent } from '../../../../shared/components/ui/row-actions-menu/row-actions-menu.component';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SwitchComponent } from '../../../../shared/components/ui/switch/switch.component';
import { DEFAULT_PAGE_SIZE, PAGE_SIZE_OPTIONS } from '../../state/setup-list-state';
import { DEACTIVATE_ACTION, RecordDeactivationService, inactiveCopy, isActiveFlag } from '../../state/record-deactivation';
import { LaborCodeDialogMode, LaborCodeFormDialogComponent, LaborCodeFormDialogData, LaborCodeFormDialogResult } from './labor-code-form-dialog.component';
import { LaborCodesApiService } from '../services/labor-codes-api.service';
import {
  LABOR_CODE_DISPLAY_FIELDS,
  LABOR_CODE_MENU,
  LaborCodeListItem,
  LaborCodeOption,
  LaborCodeScreenOptions,
  LaborCodeSearchBy,
  SubFormPermission,
} from '../models/labor-codes.models';
import { LaborRatesDialogComponent, LaborRatesDialogData } from './labor-rates-dialog.component';

/** What the list shows, kept in the page URL (?by=description&q=inst&page=2&size=50&sort=-listPrice&active=1). */
export interface LaborCodeListState {
  page: number;
  pageSize: number;
  searchBy: LaborCodeSearchBy;
  search: string;
  laborClassCd: string;
  sortBy: string | null;
  desc: boolean;
  activeOnly: boolean;
}

/** The legacy "Search By" dropdown of the search control. */
export const SEARCH_MODES: { value: LaborCodeSearchBy; label: string }[] = [
  { value: 'code', label: 'Labor CD' },
  { value: 'description', label: 'Labor Desc' },
  { value: 'class', label: 'Labor Class Code' },
];

/** Legacy multiColumnSearchCombo.MaxLength per search mode (labor_cd 24, labor_desc 80). */
export const SEARCH_MAX_LENGTH: Record<Exclude<LaborCodeSearchBy, 'class'>, number> = { code: 24, description: 80 };

const BASE_COLUMNS: DataTableColumn[] = [
  { key: 'laborCd', label: 'Labor CD' },
  { key: 'laborDesc', label: 'Labor Description' },
  { key: 'laborTypeDesc', label: 'Labor Type' },
  { key: 'laborClassDesc', label: 'Labor Class' },
  { key: 'taxCdType', label: 'Tax Code' },
  { key: 'listPrice', label: 'List Price', kind: 'decimal', scale: 2 },
  { key: 'etc', label: 'ETC', kind: 'decimal', scale: 2 },
  { key: 'numOfTrips', label: 'Trips', kind: 'integer' },
  { key: 'commonInd', label: 'Common', kind: 'flag' },
  { key: 'restrictedInd', label: 'Restricted', kind: 'flag' },
  { key: 'activeInd', label: 'Active', kind: 'flag' },
  { key: 'lastUpdateUserName', label: 'Last Updated By' },
  { key: 'lastUpdateDt', label: 'Last Updated', kind: 'dateTime' },
];

export const LABOR_CODE_COLUMNS: DataTableColumn[] = BASE_COLUMNS.map((column) => ({
  ...column,
  sortable: !(LABOR_CODE_DISPLAY_FIELDS as readonly string[]).includes(column.key),
}));

function searchModeOf(value: string | null): LaborCodeSearchBy {
  return SEARCH_MODES.some((mode) => mode.value === value) ? (value as LaborCodeSearchBy) : 'code';
}

export function readLaborCodeListState(params: ParamMap): LaborCodeListState {
  const page = Number(params.get('page'));
  const size = Number(params.get('size'));
  const sort = params.get('sort') ?? '';
  const desc = sort.startsWith('-');
  const sortName = desc ? sort.substring(1) : sort;
  const sortable = LABOR_CODE_COLUMNS.some((column) => column.key === sortName && column.sortable);
  const searchBy = searchModeOf(params.get('by'));
  return {
    page: Number.isInteger(page) && page > 0 ? page : 1,
    pageSize: PAGE_SIZE_OPTIONS.includes(size) ? size : DEFAULT_PAGE_SIZE,
    searchBy,
    search: searchBy === 'class' ? '' : (params.get('q') ?? '').slice(0, SEARCH_MAX_LENGTH[searchBy]),
    laborClassCd: searchBy === 'class' ? (params.get('class') ?? '').slice(0, 3) : '',
    sortBy: sortable ? sortName : null,
    desc: sortable && desc,
    activeOnly: params.get('active') === '1',
  };
}

export function toLaborCodeQueryParams(state: LaborCodeListState): Params {
  return {
    by: state.searchBy !== 'code' ? state.searchBy : null,
    q: state.searchBy !== 'class' && state.search ? state.search : null,
    class: state.searchBy === 'class' && state.laborClassCd ? state.laborClassCd : null,
    page: state.page > 1 ? state.page : null,
    size: state.pageSize !== DEFAULT_PAGE_SIZE ? state.pageSize : null,
    sort: state.sortBy ? (state.desc ? '-' : '') + state.sortBy : null,
    active: state.activeOnly ? '1' : null,
  };
}

type ListResult = { ok: true; page: PagedResult<LaborCodeListItem> } | { ok: false; message: string };

const NO_OPTIONS: LaborCodeScreenOptions = { laborRatesPermission: 'None' };

/**
 * Maintain > Labor > Labor Codes (legacy Labor\LaborCodesandRates.cs): the labor codes searched like the legacy search
 * control (Labor CD and Labor Desc by their first letters, Labor Class Code for the codes of one class, as the legacy
 * LaborClassWindow), paged on the server, with the add/edit popup and the Labor Rates popup of the client contracts.
 * No delete: a code is deactivated with Active.
 */
@Component({
  selector: 'app-labor-codes-list',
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
    SwitchComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './labor-codes-list.component.html',
})
export class LaborCodesListComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(LaborCodesApiService);
  private readonly deactivation = inject(RecordDeactivationService);
  private readonly dialogs = inject(DialogService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh$ = new Subject<void>();
  private readonly search$ = new Subject<string>();

  readonly title = 'Labor Codes';
  readonly columns = LABOR_CODE_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly searchModes = SEARCH_MODES;
  readonly state = signal<LaborCodeListState>(readLaborCodeListState(this.route.snapshot.queryParamMap));
  readonly result = signal<PagedResult<LaborCodeListItem> | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly searchText = signal(this.state().search);
  readonly canUpdate = signal(false);
  readonly options = signal<LaborCodeScreenOptions>(NO_OPTIONS);
  readonly laborClasses = signal<LaborCodeOption[]>([]);
  readonly rows = computed(() => (this.result()?.items ?? []) as unknown as Record<string, unknown>[]);
  readonly sort = computed<DataTableSort | null>(() => {
    const state = this.state();
    return state.sortBy ? { key: state.sortBy, direction: state.desc ? 'desc' : 'asc' } : null;
  });
  readonly searchMaxLength = computed(() => (this.state().searchBy === 'description' ? SEARCH_MAX_LENGTH.description : SEARCH_MAX_LENGTH.code));
  readonly searchPlaceholder = computed(() =>
    this.state().searchBy === 'description' ? 'First letters of the labor description' : 'First letters of the labor code',
  );
  readonly classOptions = computed(() => [
    { value: '', label: 'All labor classes' },
    ...this.laborClasses().map((option) => ({ value: option.code.trim(), label: `${option.code.trim()} - ${option.description}` })),
  ]);
  readonly canOpenRates = computed(() => this.options().laborRatesPermission !== 'None');
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('labor-codes'));
  readonly rowKey = (row: Record<string, unknown>): string => String(row['laborCd']);
  readonly rowClass = (row: Record<string, unknown>): string => (String(row['activeInd'] ?? '').trim() === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(LABOR_CODE_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));

    this.api
      .options()
      .pipe(
        catchError(() => of(NO_OPTIONS)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((options) => this.options.set(options));

    this.api
      .laborClasses()
      .pipe(
        catchError(() => of<LaborCodeOption[]>([])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((classes) => this.laborClasses.set(classes));

    combineLatest([this.route.queryParamMap, this.refresh$.pipe(startWith(undefined))])
      .pipe(
        map(([params]) => readLaborCodeListState(params)),
        switchMap((state) => {
          this.state.set(state);
          this.searchText.set(state.search);
          this.loading.set(true);
          this.error.set(null);
          return this.api
            .list({
              page: state.page,
              pageSize: state.pageSize,
              searchBy: state.searchBy,
              search: state.search || undefined,
              laborClassCd: state.laborClassCd || undefined,
              activeOnly: state.activeOnly || undefined,
              sortBy: state.sortBy ?? undefined,
              desc: state.sortBy ? state.desc : undefined,
            })
            .pipe(
              map((page): ListResult => ({ ok: true, page })),
              catchError((error: unknown) => {
                const problem = toApiProblem(error);
                const message =
                  problem.status === 0 || problem.status >= 500 || problem.status === 403
                    ? 'The labor codes could not be loaded.'
                    : problemMessage(problem, 'The labor codes could not be loaded.');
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

  /** Legacy SearchComboChanged: a new search mode clears the search. */
  onSearchByChange(value: string): void {
    const searchBy = searchModeOf(value);
    if (searchBy === this.state().searchBy) return;
    this.searchText.set('');
    this.updateState({ searchBy, search: '', laborClassCd: '', page: 1 });
  }

  onSearch(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.searchText.set(text);
    this.search$.next(text);
  }

  onClassChange(laborClassCd: string): void {
    if (laborClassCd === this.state().laborClassCd) return;
    this.updateState({ laborClassCd, page: 1 });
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

  actionsFor(row: Record<string, unknown>): RowActionItem[] {
    const items: RowActionItem[] = [{ id: 'open', label: this.canUpdate() ? 'Edit' : 'View', icon: this.canUpdate() ? 'edit' : 'view', testId: 'row-open' }];
    if (this.canUpdate() && isActiveFlag(row['activeInd'])) items.push(DEACTIVATE_ACTION);
    return items;
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    if (id === 'open') this.openForm(this.canUpdate() ? 'edit' : 'view', String(row['laborCd']));
    else if (id === 'deactivate') this.deactivate(String(row['laborCd']));
  }

  private deactivate(laborCd: string): void {
    this.deactivation
      .deactivate({
        name: `Labor code ${laborCd}`,
        load: () => this.api.get(laborCd),
        save: (record) => this.api.update(laborCd, inactiveCopy(record, 'activeInd')),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.refresh());
  }

  /** Legacy btnNew (Update only). */
  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  /** The labor rates of the client contracts (legacy sub-form permission "labor rates" of Client Profile). */
  openRates(): void {
    if (!this.canOpenRates()) return;
    this.dialogs.open<void, LaborRatesDialogData>(LaborRatesDialogComponent, {
      data: { permission: this.options().laborRatesPermission as SubFormPermission },
      size: 'xl',
      ariaLabel: 'Labor Rates',
      disableClose: true,
    });
  }

  private openForm(mode: LaborCodeDialogMode, laborCd?: string): void {
    this.dialogs
      .open<LaborCodeFormDialogResult, LaborCodeFormDialogData>(LaborCodeFormDialogComponent, {
        data: { mode, laborCd },
        size: 'lg',
        ariaLabel: mode === 'create' ? 'New Labor Code' : mode === 'edit' ? 'Edit Labor Code' : 'View Labor Code',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.refresh();
      });
  }

  private updateState(change: Partial<LaborCodeListState>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toLaborCodeQueryParams({ ...this.state(), ...change }),
      replaceUrl: change.search !== undefined && change.search !== this.state().search,
    });
  }
}
