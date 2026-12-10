import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap, Params, Router } from '@angular/router';
import { Subject, catchError, combineLatest, debounceTime, map, of, startWith, switchMap } from 'rxjs';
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
import { ProductCommentsDialogComponent, ProductCommentsDialogData } from './product-comments-dialog.component';
import { ProductComponentsDialogComponent, ProductComponentsDialogData, ProductComponentsDialogResult } from './product-components-dialog.component';
import { ProductDialogMode, ProductFormDialogComponent, ProductFormDialogData, ProductFormDialogResult } from './product-form-dialog.component';
import { searchProblem } from '../rules/product-form.rules';
import { ProductHistoryDialogComponent, ProductHistoryDialogData } from './product-history-dialog.component';
import { ProductsApiService } from '../services/products-api.service';
import { PRODUCT_MENU, PRODUCT_SEARCH_MODES, ProductCodeOption, ProductListItem, ProductOptions, ProductSearchBy } from '../models/products.models';

/** What the list shows, kept in the page URL (?by=productDesc&q=CABLE&page=2&size=50&sort=-productDesc&active=1). */
export interface ProductListState {
  page: number;
  pageSize: number;
  searchBy: ProductSearchBy;
  search: string;
  sortBy: string | null;
  desc: boolean;
  activeOnly: boolean;
}

export const PRODUCT_COLUMNS: DataTableColumn[] = [
  { key: 'productId', label: 'Product ID', sortable: true },
  { key: 'productDesc', label: 'Product Desc', sortable: true },
  { key: 'manufName', label: 'Manuf Name', sortable: true },
  { key: 'manufId', label: 'Manuf ID', kind: 'integer' },
  { key: 'manufShortName', label: 'Manuf Short Name', sortable: true },
  { key: 'prodClassCd', label: 'Product Class Cd', sortable: true },
  { key: 'stockingCd', label: 'Stocking Code', sortable: true },
  { key: 'prodInvTypeCd', label: 'Inventory Tracking', sortable: true },
  { key: 'mfgListPrice', label: 'List Price', kind: 'decimal', scale: 2, sortable: true },
  { key: 'serialInd', label: 'Serial Ind', kind: 'flag', sortable: true },
  { key: 'countableInd', label: 'Countable Ind', kind: 'flag', sortable: true },
  { key: 'bundledProdInd', label: 'Bundled Ind', kind: 'flag', sortable: true },
  { key: 'activeInd', label: 'Active', kind: 'flag', sortable: true },
  { key: 'lastUpdateDt', label: 'Last Updated', kind: 'dateTime', sortable: true },
];

const SEARCH_MODES = PRODUCT_SEARCH_MODES.map((mode) => mode.value);

export function readProductListState(params: ParamMap): ProductListState {
  const page = Number(params.get('page'));
  const size = Number(params.get('size'));
  const sort = params.get('sort') ?? '';
  const desc = sort.startsWith('-');
  const sortName = desc ? sort.substring(1) : sort;
  const sortable = PRODUCT_COLUMNS.some((column) => column.key === sortName && column.sortable);
  const by = params.get('by') as ProductSearchBy | null;
  return {
    page: Number.isInteger(page) && page > 0 ? page : 1,
    pageSize: PAGE_SIZE_OPTIONS.includes(size) ? size : DEFAULT_PAGE_SIZE,
    searchBy: by && SEARCH_MODES.includes(by) ? by : 'productId',
    search: (params.get('q') ?? '').slice(0, 100),
    sortBy: sortable ? sortName : null,
    desc: sortable && desc,
    activeOnly: params.get('active') === '1',
  };
}

export function toProductQueryParams(state: ProductListState): Params {
  return {
    page: state.page > 1 ? state.page : null,
    size: state.pageSize !== DEFAULT_PAGE_SIZE ? state.pageSize : null,
    by: state.searchBy !== 'productId' ? state.searchBy : null,
    q: state.search || null,
    sort: state.sortBy ? (state.desc ? '-' : '') + state.sortBy : null,
    active: state.activeOnly ? '1' : null,
  };
}

type ListResult = { ok: true; page: PagedResult<ProductListItem> } | { ok: false; message: string };

const NO_OPTIONS: ProductOptions = { componentsPermission: 'None', commentsPermission: 'None', serialIndicatorPermission: 'None' };

/**
 * Maintain > Products (legacy menu "Product Maintain"): the server-paged product list with the four legacy search modes
 * (Product ID, Product Desc, Product Class Cd, Contained Phrase), the add/edit popup and the Components, Internal
 * Comments and Product History popups.
 */
@Component({
  selector: 'app-products-list',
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
  templateUrl: './products-list.component.html',
})
export class ProductsListComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(ProductsApiService);
  private readonly dialogs = inject(DialogService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh$ = new Subject<void>();
  private readonly search$ = new Subject<string>();

  readonly title = 'Products';
  readonly columns = PRODUCT_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly searchModes = PRODUCT_SEARCH_MODES.map((mode) => ({ value: mode.value, label: mode.label }));
  readonly state = signal<ProductListState>(readProductListState(this.route.snapshot.queryParamMap));
  readonly result = signal<PagedResult<ProductListItem> | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly searchText = signal(this.state().search);
  readonly searchError = signal<string | null>(null);
  readonly canUpdate = signal(false);
  readonly options = signal<ProductOptions>(NO_OPTIONS);
  readonly classes = signal<ProductCodeOption[]>([]);
  readonly rows = computed(() => (this.result()?.items ?? []) as unknown as Record<string, unknown>[]);
  readonly sort = computed<DataTableSort | null>(() => {
    const state = this.state();
    return state.sortBy ? { key: state.sortBy, direction: state.desc ? 'desc' : 'asc' } : null;
  });
  readonly classOptions = computed(() => this.classes().map((c) => ({ value: c.code, label: `${c.code} - ${c.description}` })));
  readonly placeholder = computed(() => {
    switch (this.state().searchBy) {
      case 'productDesc':
        return 'First letters of the Product Desc (3 at least)';
      case 'containedPhrase':
        return 'Text in the Product ID or Desc (10 at most)';
      default:
        return 'First letters of the Product ID (? for any character)';
    }
  });
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('products'));
  readonly rowKey = (row: Record<string, unknown>): string => String(row['productKey']);
  readonly rowClass = (row: Record<string, unknown>): string => (row['activeInd'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(PRODUCT_MENU)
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
      .productClasses()
      .pipe(
        catchError(() => of<ProductCodeOption[]>([])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((classes) => this.classes.set(classes));

    combineLatest([this.route.queryParamMap, this.refresh$.pipe(startWith(undefined))])
      .pipe(
        map(([params]) => readProductListState(params)),
        switchMap((state) => {
          this.state.set(state);
          this.searchText.set(state.search);
          const problem = searchProblem(state.searchBy, state.search);
          this.searchError.set(problem);
          if (problem) return of<ListResult | null>(null);
          this.loading.set(true);
          this.error.set(null);
          return this.api
            .list({
              page: state.page,
              pageSize: state.pageSize,
              searchBy: state.searchBy,
              search: state.search || undefined,
              sortBy: state.sortBy ?? undefined,
              desc: state.sortBy ? state.desc : undefined,
              activeOnly: state.activeOnly || undefined,
            })
            .pipe(
              map((page): ListResult => ({ ok: true, page })),
              catchError((error: unknown) => {
                const problem = toApiProblem(error);
                const message =
                  problem.status === 0 || problem.status >= 500 || problem.status === 403
                    ? 'The products could not be loaded.'
                    : problemMessage(problem, 'The products could not be loaded.');
                return of<ListResult>({ ok: false, message });
              }),
            );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        this.loading.set(false);
        if (!result) return;
        if (result.ok) this.result.set(result.page);
        else this.error.set(result.message);
      });

    this.search$
      .pipe(
        debounceTime(400),
        map((text) => text.trim()),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((search) => {
        const problem = searchProblem(this.state().searchBy, search);
        this.searchError.set(problem);
        if (!problem && search !== this.state().search) this.updateState({ search, page: 1 });
      });
  }

  onSearch(event: Event): void {
    const input = event.target as HTMLInputElement;
    const text = this.state().searchBy === 'productId' ? input.value.toUpperCase() : input.value;
    if (text !== input.value) input.value = text;
    this.searchText.set(text);
    this.search$.next(text);
  }

  onSearchByChange(value: string): void {
    const searchBy = SEARCH_MODES.includes(value as ProductSearchBy) ? (value as ProductSearchBy) : 'productId';
    if (searchBy === this.state().searchBy) return;
    this.searchError.set(null);
    this.updateState({ searchBy, search: '', page: 1 });
  }

  /** Legacy Product Class Cd search: the products of the class picked in the dropdown. */
  onClassChange(code: string): void {
    this.updateState({ search: code, page: 1 });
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

  /** Legacy buttons: Components for bundled products and Internal Comments follow their sub-form permissions. */
  actionsFor(row: Record<string, unknown>): RowActionItem[] {
    const options = this.options();
    const items: RowActionItem[] = [
      { id: 'open', label: this.canUpdate() ? 'Edit' : 'View', icon: this.canUpdate() ? 'edit' : 'view', testId: 'row-open' },
    ];
    if (options.componentsPermission !== 'None' && row['bundledProdInd'] === 'Y') {
      items.push({ id: 'components', label: 'Components', icon: 'view', testId: 'row-components' });
    }
    if (options.commentsPermission !== 'None') {
      items.push({ id: 'comments', label: 'Internal Comments', icon: 'view', testId: 'row-comments' });
    }
    items.push({ id: 'history', label: 'Product History', icon: 'view', testId: 'row-history' });
    return items;
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    const product = row as unknown as ProductListItem;
    if (id === 'open') this.openForm(this.canUpdate() ? 'edit' : 'view', product.productKey);
    else if (id === 'components') this.openComponents(product);
    else if (id === 'comments') this.openComments(product);
    else if (id === 'history') this.openHistory(product);
  }

  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  private openForm(mode: ProductDialogMode, productKey?: number): void {
    this.dialogs
      .open<ProductFormDialogResult, ProductFormDialogData>(ProductFormDialogComponent, {
        data: { mode, productKey },
        size: 'xl',
        ariaLabel: mode === 'create' ? 'New Product' : mode === 'edit' ? 'Edit Product' : 'View Product',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.refresh();
      });
  }

  private openComponents(product: ProductListItem): void {
    const permission = this.options().componentsPermission;
    this.dialogs
      .open<ProductComponentsDialogResult, ProductComponentsDialogData>(ProductComponentsDialogComponent, {
        data: { productKey: product.productKey, permission },
        size: 'xl',
        ariaLabel: 'Components',
        disableClose: permission === 'Update',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.refresh();
      });
  }

  private openComments(product: ProductListItem): void {
    this.dialogs.open<void, ProductCommentsDialogData>(ProductCommentsDialogComponent, {
      data: { productKey: product.productKey, productId: product.productId, productDesc: product.productDesc, permission: this.options().commentsPermission },
      size: 'xl',
      ariaLabel: 'Internal Comments',
    });
  }

  private openHistory(product: ProductListItem): void {
    this.dialogs.open<void, ProductHistoryDialogData>(ProductHistoryDialogComponent, {
      data: { productKey: product.productKey, productId: product.productId, productDesc: product.productDesc },
      size: 'xl',
      ariaLabel: 'Product History',
    });
  }

  private updateState(change: Partial<ProductListState>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toProductQueryParams({ ...this.state(), ...change }),
      replaceUrl: change.search !== undefined && change.search !== this.state().search,
    });
  }
}
