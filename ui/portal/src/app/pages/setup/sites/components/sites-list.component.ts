import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap, Params, Router } from '@angular/router';
import { Subject, catchError, combineLatest, map, of, startWith, switchMap } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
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
import { formatToMask } from '../../../../shared/utils/input-mask';
import { DEFAULT_PAGE_SIZE, PAGE_SIZE_OPTIONS } from '../../state/setup-list-state';
import { DEACTIVATE_ACTION, RecordDeactivationService, inactiveCopy, isActiveFlag } from '../../state/record-deactivation';
import { cleanSearchValue, searchError } from '../rules/site-form.rules';
import { SiteCommentsDialogComponent, SiteCommentsDialogData } from './site-comments-dialog.component';
import { SiteContactsDialogComponent, SiteContactsDialogData } from './site-contacts-dialog.component';
import { SiteDialogMode, SiteFormDialogComponent, SiteFormDialogData, SiteFormDialogResult } from './site-form-dialog.component';
import { SiteHistoryDialogComponent, SiteHistoryDialogData } from './site-history-dialog.component';
import { SitesApiService } from '../services/sites-api.service';
import {
  DEFAULT_SEARCH_MODE,
  SITE_MENU,
  SITE_SEARCH_OPTIONS,
  SITE_SORT_KEYS,
  SiteClientOption,
  SiteCodeOption,
  SiteOptions,
  SiteSearchMode,
  SiteSearchOption,
  SiteSummaryDto,
} from '../models/sites.models';

/** What the list shows, kept in the page URL (?by=siteName&q=ACME&page=2&size=50&sort=-siteName). */
export interface SiteListState {
  searchBy: SiteSearchMode;
  search: string;
  page: number;
  pageSize: number;
  sortBy: string | null;
  desc: boolean;
}

const BASE_COLUMNS: DataTableColumn[] = [
  { key: 'siteId', label: 'Site Id', kind: 'integer' },
  { key: 'siteName', label: 'Site Name' },
  { key: 'sitePhoneNum', label: 'Phone Number' },
  { key: 'siteAddr1', label: 'Address 1' },
  { key: 'siteAddr2', label: 'Address 2' },
  { key: 'siteCity', label: 'City' },
  { key: 'siteState', label: 'State' },
  { key: 'siteZip', label: 'Zip' },
  { key: 'countryName', label: 'Country' },
  { key: 'storeNum', label: 'Store #' },
  { key: 'custSiteCd', label: 'Site Code' },
  { key: 'clientUid', label: 'Client Code' },
  { key: 'caLocationCd', label: 'Location Code' },
  { key: 'activeInd', label: 'Active', kind: 'flag' },
];

export const SITE_COLUMNS: DataTableColumn[] = BASE_COLUMNS.map((column) => ({
  ...column,
  sortable: (SITE_SORT_KEYS as readonly string[]).includes(column.key),
}));

export function searchOptionOf(mode: string | null | undefined): SiteSearchOption {
  return SITE_SEARCH_OPTIONS.find((option) => option.value === mode) ?? SITE_SEARCH_OPTIONS.find((option) => option.value === DEFAULT_SEARCH_MODE)!;
}

export function readSiteListState(params: ParamMap): SiteListState {
  const page = Number(params.get('page'));
  const size = Number(params.get('size'));
  const sort = params.get('sort') ?? '';
  const desc = sort.startsWith('-');
  const sortName = desc ? sort.substring(1) : sort;
  const sortable = (SITE_SORT_KEYS as readonly string[]).includes(sortName);
  const option = searchOptionOf(params.get('by'));
  return {
    searchBy: option.value,
    search: cleanSearchValue(option, (params.get('q') ?? '').slice(0, 100)),
    page: Number.isInteger(page) && page > 0 ? page : 1,
    pageSize: PAGE_SIZE_OPTIONS.includes(size) ? size : DEFAULT_PAGE_SIZE,
    sortBy: sortable ? sortName : null,
    desc: sortable && desc,
  };
}

export function toSiteQueryParams(state: SiteListState): Params {
  return {
    by: state.searchBy !== DEFAULT_SEARCH_MODE ? state.searchBy : null,
    q: state.search || null,
    page: state.page > 1 ? state.page : null,
    size: state.pageSize !== DEFAULT_PAGE_SIZE ? state.pageSize : null,
    sort: state.sortBy ? (state.desc ? '-' : '') + state.sortBy : null,
  };
}

/** The phone and zip shown in the shape of the country masks, as the legacy search popup shows them. */
export function displayRow(row: SiteSummaryDto): Record<string, unknown> {
  return {
    ...row,
    sitePhoneNum: formatToMask(row.sitePhoneNum, row.phoneMask),
    siteZip: formatToMask(row.siteZip, row.zipMask),
    countryName: row.countryName || row.siteCountry,
  };
}

type ListResult = { ok: true; page: PagedResult<SiteSummaryDto> } | { ok: false; message: string };

const NO_OPTIONS: SiteOptions = { editLockedSitesPermission: 'None' };

/**
 * Maintain > Sites (legacy SitesMaint.cs): the Search Site bar with the nine legacy Search By options, the sites it
 * finds (paged on the server; dbo.site has half a million rows), New Site, and per site the add/edit popup and the Site
 * Contacts, Site Comments and Site History popups. A search that finds one site opens it, like the legacy screen. No
 * delete: a site is deactivated.
 */
@Component({
  selector: 'app-sites-list',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, PaginationComponent, RowActionsMenuComponent, SelectFieldComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './sites-list.component.html',
})
export class SitesListComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(SitesApiService);
  private readonly deactivation = inject(RecordDeactivationService);
  private readonly dialogs = inject(DialogService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh$ = new Subject<void>();
  /** Set by a search the user started: one site found opens it (legacy RefreshScreen of a single match). */
  private openSingleMatch = false;

  readonly title = 'Sites';
  readonly columns = SITE_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly searchOptions = SITE_SEARCH_OPTIONS.map((option) => ({ value: option.value, label: option.label }));
  readonly state = signal<SiteListState>(readSiteListState(this.route.snapshot.queryParamMap));
  readonly searchBy = signal<SiteSearchMode>(this.state().searchBy);
  readonly searchText = signal(this.state().search);
  readonly searchMessage = signal<string | null>(null);
  readonly result = signal<PagedResult<SiteSummaryDto> | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);
  readonly options = signal<SiteOptions>(NO_OPTIONS);
  readonly clients = signal<SiteClientOption[]>([]);
  readonly countries = signal<SiteCodeOption[]>([]);
  readonly option = computed(() => searchOptionOf(this.searchBy()));
  readonly pickerOptions = computed(() => {
    const option = this.option();
    if (option.picker === 'client') {
      return this.clients().map((client) => ({ value: client.clientUid, label: `${client.clientName ?? client.clientUid} (${client.clientUid})` }));
    }
    if (option.picker === 'country') return this.countries().map((country) => ({ value: country.code, label: `${country.description} (${country.code})` }));
    return [];
  });
  readonly rows = computed(() => (this.result()?.items ?? []).map(displayRow));
  readonly sort = computed<DataTableSort | null>(() => {
    const state = this.state();
    return state.sortBy ? { key: state.sortBy, direction: state.desc ? 'desc' : 'asc' } : null;
  });
  readonly emptyText = computed(() =>
    this.state().search ? 'No sites match your search.' : 'Choose what to search by, enter the value and press Search to find sites.',
  );
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('sites'));
  readonly rowKey = (row: Record<string, unknown>): string => String(row['siteId']);
  readonly rowClass = (row: Record<string, unknown>): string => (row['activeInd'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(SITE_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));

    this.api
      .options()
      .pipe(
        catchError(() => of(NO_OPTIONS)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((options) => this.options.set(options));

    // Legacy Sites_Load / SitesMaint_Shown fill the Assigned Client and Site Country search lists.
    this.api
      .clients()
      .pipe(
        catchError(() => of<SiteClientOption[]>([])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((clients) => this.clients.set(clients));
    this.api
      .searchCountries()
      .pipe(
        catchError(() => of<SiteCodeOption[]>([])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((countries) => this.countries.set(countries));

    combineLatest([this.route.queryParamMap, this.refresh$.pipe(startWith(undefined))])
      .pipe(
        map(([params]) => readSiteListState(params)),
        switchMap((state) => {
          this.state.set(state);
          this.searchBy.set(state.searchBy);
          this.searchText.set(state.search);
          this.error.set(null);
          if (!state.search) {
            this.loading.set(false);
            return of<ListResult | null>(null);
          }
          this.loading.set(true);
          return this.api
            .search({
              searchBy: state.searchBy,
              search: state.search,
              page: state.page,
              pageSize: state.pageSize,
              sortBy: state.sortBy ?? undefined,
              desc: state.sortBy ? state.desc : undefined,
            })
            .pipe(
              map((page): ListResult => ({ ok: true, page })),
              catchError((error: unknown) => {
                const problem = toApiProblem(error);
                const message =
                  problem.code === ProblemCodes.validationFailed ? problemMessage(problem) : 'The sites could not be loaded.';
                return of<ListResult>({ ok: false, message });
              }),
            );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        this.loading.set(false);
        const openSingle = this.openSingleMatch;
        this.openSingleMatch = false;
        if (!result) {
          this.result.set(null);
          return;
        }
        if (!result.ok) {
          this.result.set(null);
          this.error.set(result.message);
          return;
        }
        this.result.set(result.page);
        if (openSingle && result.page.totalCount === 1 && result.page.items.length === 1) {
          this.openSite(result.page.items[0]);
        }
      });
  }

  /** Legacy SearchComboChanged: a new option starts an empty search box. */
  onSearchByChange(mode: string): void {
    const option = searchOptionOf(mode);
    if (option.value === this.searchBy()) return;
    this.searchBy.set(option.value);
    this.searchText.set('');
    this.searchMessage.set(null);
  }

  /** Site ID and Site Phone # keep digits only (legacy RemoveSpecialChar). */
  onSearchInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (this.option().digitsOnly) {
      const digits = input.value.replace(/\D/g, '');
      if (digits !== input.value) input.value = digits;
    }
    this.searchText.set(input.value);
    this.searchMessage.set(null);
  }

  /** Legacy ComboBoxOnLeave: picking a client or a country searches at once. */
  onPick(value: string): void {
    this.searchText.set(value);
    this.submit();
  }

  submit(): void {
    const option = this.option();
    const value = cleanSearchValue(option, this.searchText());
    const message = searchError(option, value);
    if (message) {
      this.searchMessage.set(message);
      return;
    }
    this.searchMessage.set(null);
    this.searchText.set(value);
    this.openSingleMatch = true;
    const state = this.state();
    if (state.searchBy === option.value && state.search === value && state.page === 1) {
      this.refresh$.next();
    } else {
      this.updateState({ searchBy: option.value, search: value, page: 1 });
    }
  }

  /** Legacy Reset: an empty search with the default option. */
  reset(): void {
    this.searchBy.set(DEFAULT_SEARCH_MODE);
    this.searchText.set('');
    this.searchMessage.set(null);
    this.updateState({ searchBy: DEFAULT_SEARCH_MODE, search: '', page: 1, sortBy: null, desc: false });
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

  refresh(): void {
    this.refresh$.next();
  }

  /** A locked site opens read-only unless the user has the sub-form permission "Edit Locked Sites". */
  canEdit(lockedInd: unknown): boolean {
    const locked = String(lockedInd ?? '').trim().toUpperCase() === 'Y';
    return this.canUpdate() && (!locked || this.options().editLockedSitesPermission === 'Update');
  }

  actionsFor(row: Record<string, unknown>): RowActionItem[] {
    const edit = this.canEdit(row['siteLockedInd']);
    return [
      { id: 'open', label: edit ? 'Edit' : 'View', icon: edit ? 'edit' : 'view', testId: 'row-open' },
      { id: 'contacts', label: 'Contacts', icon: 'view', testId: 'row-contacts' },
      { id: 'comments', label: 'Comments', icon: 'view', testId: 'row-comments' },
      { id: 'history', label: 'Site History', icon: 'view', testId: 'row-history' },
      ...(edit && isActiveFlag(row['activeInd']) ? [DEACTIVATE_ACTION] : []),
    ];
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    const siteId = Number(row['siteId']);
    const siteName = String(row['siteName'] ?? '');
    const locked = String(row['siteLockedInd'] ?? '').toUpperCase() === 'Y';
    if (id === 'open') this.openForm(this.canEdit(row['siteLockedInd']) ? 'edit' : 'view', siteId);
    else if (id === 'contacts') this.openContacts(siteId, siteName, locked);
    else if (id === 'comments') this.openComments(siteId, siteName, locked);
    else if (id === 'history') this.openHistory(siteId, siteName);
    else if (id === 'deactivate' && this.canEdit(row['siteLockedInd'])) this.deactivate(siteId, siteName);
  }

  private deactivate(siteId: number, siteName: string): void {
    this.deactivation
      .deactivate({
        name: `Site ${siteId} ${siteName}`.trim(),
        load: () => this.api.get(siteId),
        save: (record) => this.api.update(siteId, inactiveCopy(record, 'activeInd')),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.refresh());
  }

  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  /** Legacy btnContact_Click: the contacts of a locked site are read-only (GetFormMode is V). */
  openContacts(siteId: number, siteName: string, locked: boolean): void {
    this.dialogs.open<void, SiteContactsDialogData>(SiteContactsDialogComponent, {
      data: { siteId, siteName, permission: this.canUpdate() && !locked ? 'Update' : 'View' },
      size: 'xl',
      ariaLabel: 'Site Contacts',
    });
  }

  /** Legacy btnComment_Click: the comment of a locked site is read-only (GetFormMode is V). */
  openComments(siteId: number, siteName: string, locked: boolean): void {
    const permission = this.canUpdate() && !locked ? 'Update' : 'View';
    this.dialogs.open<void, SiteCommentsDialogData>(SiteCommentsDialogComponent, {
      data: { siteId, siteName, permission },
      size: 'lg',
      ariaLabel: 'Site Comments',
      disableClose: permission === 'Update',
    });
  }

  /** Legacy btnSiteHistory_Click. */
  openHistory(siteId: number, siteName: string): void {
    this.dialogs.open<void, SiteHistoryDialogData>(SiteHistoryDialogComponent, {
      data: { siteId, siteName },
      size: 'xl',
      ariaLabel: 'Site History',
    });
  }

  private openSite(row: SiteSummaryDto): void {
    this.openForm(this.canEdit(row.siteLockedInd) ? 'edit' : 'view', row.siteId);
  }

  private openForm(mode: SiteDialogMode, siteId?: number): void {
    this.dialogs
      .open<SiteFormDialogResult, SiteFormDialogData>(SiteFormDialogComponent, {
        data: { mode, siteId },
        size: 'xl',
        ariaLabel: mode === 'create' ? 'New Site' : mode === 'edit' ? 'Edit Site' : 'View Site',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.refresh();
      });
  }

  private updateState(change: Partial<SiteListState>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toSiteQueryParams({ ...this.state(), ...change }),
    });
  }
}
