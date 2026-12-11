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
import { VendorContactsDialogComponent, VendorContactsDialogData } from './vendor-contacts-dialog.component';
import { VendorEmployeesDialogComponent, VendorEmployeesDialogData } from './vendor-employees-dialog.component';
import { VendorFindByEmployeeDialogComponent, VendorFindByEmployeeResult } from './vendor-find-by-employee-dialog.component';
import { VendorDialogMode, VendorFormDialogComponent, VendorFormDialogData, VendorFormDialogResult } from './vendor-form-dialog.component';
import { VendorsApiService } from '../services/vendors-api.service';
import { PRODUCT_ONLY_TYPE, SubFormPermission, VENDOR_DISPLAY_FIELDS, VENDOR_MENU, VendorDto, VendorOptions } from '../models/vendors.models';

/** What the list shows, kept in the page URL (?page=2&size=50&q=acme&sort=-vndrName&all=1). */
export interface VendorListState {
  page: number;
  pageSize: number;
  search: string;
  sortBy: string | null;
  desc: boolean;
  includeInactive: boolean;
}

const BASE_COLUMNS: DataTableColumn[] = [
  { key: 'vndrId', label: 'Vendor ID', kind: 'integer' },
  { key: 'vndrName', label: 'Vendor Name' },
  { key: 'vndrTypeDesc', label: 'Vendor Type' },
  { key: 'termsCd', label: 'Terms' },
  { key: 'vndrCity', label: 'City' },
  { key: 'vndrState', label: 'State' },
  { key: 'vndrCountry', label: 'Country' },
  { key: 'vndrPhoneNum', label: 'Phone' },
  { key: 'acctngVndrCd', label: 'Accounting Code' },
  { key: 'activeInd', label: 'Active', kind: 'flag' },
  { key: 'lastUpdateUserName', label: 'Last Updated By' },
  { key: 'lastUpdateDt', label: 'Last Updated', kind: 'dateTime' },
];

export const VENDOR_COLUMNS: DataTableColumn[] = BASE_COLUMNS.map((column) => ({
  ...column,
  sortable: !(VENDOR_DISPLAY_FIELDS as readonly string[]).includes(column.key),
}));

export function readVendorListState(params: ParamMap): VendorListState {
  const page = Number(params.get('page'));
  const size = Number(params.get('size'));
  const sort = params.get('sort') ?? '';
  const desc = sort.startsWith('-');
  const sortName = desc ? sort.substring(1) : sort;
  const sortable = VENDOR_COLUMNS.some((column) => column.key === sortName && column.sortable);
  return {
    page: Number.isInteger(page) && page > 0 ? page : 1,
    pageSize: PAGE_SIZE_OPTIONS.includes(size) ? size : DEFAULT_PAGE_SIZE,
    search: (params.get('q') ?? '').slice(0, 200),
    sortBy: sortable ? sortName : null,
    desc: sortable && desc,
    includeInactive: params.get('all') === '1',
  };
}

export function toVendorQueryParams(state: VendorListState): Params {
  return {
    page: state.page > 1 ? state.page : null,
    size: state.pageSize !== DEFAULT_PAGE_SIZE ? state.pageSize : null,
    q: state.search || null,
    sort: state.sortBy ? (state.desc ? '-' : '') + state.sortBy : null,
    all: state.includeInactive ? '1' : null,
  };
}

/** Legacy search: a number finds one Vendor ID; text searches the vendor name (and the other text columns). */
export function vendorIdOf(search: string): number | undefined {
  return /^\d{1,9}$/.test(search.trim()) ? Number(search.trim()) : undefined;
}

type ListResult = { ok: true; page: PagedResult<VendorDto> } | { ok: false; message: string };

const NO_OPTIONS: VendorOptions = { employeePermission: 'None', contactPermission: 'None' };

/** Maintain > Vendors > Vendors: the list with its add/edit, contacts, employees and find-by-employee popups. No delete. */
@Component({
  selector: 'app-vendors-list',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, PaginationComponent, RowActionsMenuComponent, SwitchComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './vendors-list.component.html',
})
export class VendorsListComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(VendorsApiService);
  private readonly deactivation = inject(RecordDeactivationService);
  private readonly dialogs = inject(DialogService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh$ = new Subject<void>();
  private readonly search$ = new Subject<string>();

  readonly title = 'Vendors';
  readonly columns = VENDOR_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly state = signal<VendorListState>(readVendorListState(this.route.snapshot.queryParamMap));
  readonly result = signal<PagedResult<VendorDto> | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly searchText = signal(this.state().search);
  readonly canUpdate = signal(false);
  readonly options = signal<VendorOptions>(NO_OPTIONS);
  readonly rows = computed(() => (this.result()?.items ?? []) as unknown as Record<string, unknown>[]);
  readonly sort = computed<DataTableSort | null>(() => {
    const state = this.state();
    return state.sortBy ? { key: state.sortBy, direction: state.desc ? 'desc' : 'asc' } : null;
  });
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('vendors'));
  readonly rowKey = (row: Record<string, unknown>): string => String(row['vndrId']);
  readonly rowClass = (row: Record<string, unknown>): string => (row['activeInd'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(VENDOR_MENU)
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
        map(([params]) => readVendorListState(params)),
        switchMap((state) => {
          this.state.set(state);
          this.searchText.set(state.search);
          this.loading.set(true);
          this.error.set(null);
          const vndrId = vendorIdOf(state.search);
          return this.api
            .list({
              page: state.page,
              pageSize: state.pageSize,
              search: vndrId === undefined ? state.search || undefined : undefined,
              vndrId,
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
                    ? 'The vendors could not be loaded.'
                    : problemMessage(problem, 'The vendors could not be loaded.');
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

  /** Legacy buttons: Vendor Contact and Vendor Employee follow their sub-form permissions; no Vendor Employee for Product Only. */
  actionsFor(row: Record<string, unknown>): RowActionItem[] {
    const options = this.options();
    const items: RowActionItem[] = [
      { id: 'open', label: this.canUpdate() ? 'Edit' : 'View', icon: this.canUpdate() ? 'edit' : 'view', testId: 'row-open' },
    ];
    if (options.contactPermission !== 'None') {
      items.push({ id: 'contacts', label: 'Vendor Contacts', icon: 'view', testId: 'row-contacts' });
    }
    if (options.employeePermission !== 'None' && String(row['vndrTypeCd'] ?? '').trim().toUpperCase() !== PRODUCT_ONLY_TYPE) {
      items.push({ id: 'employees', label: 'Vendor Employees', icon: 'view', testId: 'row-employees' });
    }
    if (this.canUpdate() && isActiveFlag(row['activeInd'])) items.push(DEACTIVATE_ACTION);
    return items;
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    const vndrId = Number(row['vndrId']);
    const vndrName = String(row['vndrName'] ?? '');
    if (id === 'open') this.openForm(this.canUpdate() ? 'edit' : 'view', vndrId);
    else if (id === 'contacts') this.openContacts(vndrId, vndrName);
    else if (id === 'employees') this.openEmployees(vndrId, vndrName);
    else if (id === 'deactivate') this.deactivate(vndrId, vndrName);
  }

  private deactivate(vndrId: number, vndrName: string): void {
    this.deactivation
      .deactivate({
        name: `Vendor ${vndrName}`.trim(),
        load: () => this.api.get(vndrId),
        save: (record) => this.api.update(vndrId, inactiveCopy(record, 'activeInd')),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.refresh());
  }

  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  /** Legacy search by Employee ID or Employee Last Name: opens the vendor that was picked. */
  findByEmployee(): void {
    this.dialogs
      .open<VendorFindByEmployeeResult>(VendorFindByEmployeeDialogComponent, { size: 'lg', ariaLabel: 'Find a vendor by employee' })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.openForm(this.canUpdate() ? 'edit' : 'view', result.vndrId);
      });
  }

  openContacts(vndrId: number, vndrName: string): void {
    this.dialogs.open<void, VendorContactsDialogData>(VendorContactsDialogComponent, {
      data: { vndrId, vndrName, permission: this.options().contactPermission as SubFormPermission },
      size: 'xl',
      ariaLabel: 'Vendor Contacts',
    });
  }

  openEmployees(vndrId: number, vndrName: string): void {
    this.dialogs.open<void, VendorEmployeesDialogData>(VendorEmployeesDialogComponent, {
      data: { vndrId, vndrName, permission: this.options().employeePermission as SubFormPermission },
      size: 'lg',
      ariaLabel: 'Vendor Employees',
    });
  }

  private openForm(mode: VendorDialogMode, vndrId?: number): void {
    this.dialogs
      .open<VendorFormDialogResult, VendorFormDialogData>(VendorFormDialogComponent, {
        data: { mode, vndrId },
        size: 'xl',
        ariaLabel: mode === 'create' ? 'New Vendor' : mode === 'edit' ? 'Edit Vendor' : 'View Vendor',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.refresh();
      });
  }

  private updateState(change: Partial<VendorListState>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toVendorQueryParams({ ...this.state(), ...change }),
      replaceUrl: change.search !== undefined && change.search !== this.state().search,
    });
  }
}
