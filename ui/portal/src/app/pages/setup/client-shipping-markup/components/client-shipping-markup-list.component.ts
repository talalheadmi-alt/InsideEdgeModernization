import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, debounceTime, distinctUntilChanged, filter, map, of, startWith, switchMap } from 'rxjs';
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
import { DEFAULT_PAGE_SIZE, PAGE_SIZE_OPTIONS } from '../../state/setup-list-state';
import {
  ClientShippingMarkupDialogMode,
  ClientShippingMarkupFormDialogComponent,
  ClientShippingMarkupFormDialogData,
  ClientShippingMarkupFormDialogResult,
} from './client-shipping-markup-form-dialog.component';
import { ClientShippingMarkupApiService } from '../services/client-shipping-markup-api.service';
import { CLIENT_SHIPPING_MARKUP_DISPLAY_FIELDS, CLIENT_SHIPPING_MARKUP_MENU, ClientShippingMarkupDto, ClientShippingMarkupKey } from '../models/client-shipping-markup.models';

export const CLIENT_SHIPPING_MARKUP_COLUMNS: DataTableColumn[] = [
  { key: 'clientId', label: 'Client Id', kind: 'integer' },
  { key: 'clientName', label: 'Client Name' },
  { key: 'contractCd', label: 'Contract Cd' },
  { key: 'shipCd', label: 'Shipping Cd' },
  { key: 'shipDesc', label: 'Shipping Description' },
  { key: 'carrierCd', label: 'Carrier Cd' },
  { key: 'markupPct', label: 'Markup Percentage', kind: 'decimal' },
  { key: 'lastUpdateUserName', label: 'Last Update By' },
  { key: 'lastUpdateDt', label: 'Last Update Date', kind: 'dateTime' },
].map((column) => ({ ...column, sortable: !(CLIENT_SHIPPING_MARKUP_DISPLAY_FIELDS as readonly string[]).includes(column.key) })) as DataTableColumn[];

type ListResult = { ok: true; page: PagedResult<ClientShippingMarkupDto> } | { ok: false; message: string };

interface ListState {
  page: number;
  pageSize: number;
  search: string;
  sortBy: string | null;
  desc: boolean;
}

/** Maintain > Shipping > Client Shipping Markup (legacy "Client Ship Method"): add and edit; no delete (legacy had none). */
@Component({
  selector: 'app-client-shipping-markup-list',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, PaginationComponent, RowActionsMenuComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './client-shipping-markup-list.component.html',
})
export class ClientShippingMarkupListComponent {
  private readonly api = inject(ClientShippingMarkupApiService);
  private readonly dialogs = inject(DialogService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh$ = new Subject<void>();
  private readonly search$ = new Subject<string>();
  private readonly state$ = new Subject<ListState>();

  readonly title = 'Client Shipping Markup';
  readonly columns = CLIENT_SHIPPING_MARKUP_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly state = signal<ListState>({ page: 1, pageSize: DEFAULT_PAGE_SIZE, search: '', sortBy: null, desc: false });
  readonly result = signal<PagedResult<ClientShippingMarkupDto> | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);
  readonly rows = computed(() => (this.result()?.items ?? []) as unknown as Record<string, unknown>[]);
  readonly sort = computed<DataTableSort | null>(() => {
    const state = this.state();
    return state.sortBy ? { key: state.sortBy, direction: state.desc ? 'desc' : 'asc' } : null;
  });
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('client-shipping-markup'));
  readonly rowKey = (row: Record<string, unknown>): string => `${row['clientId']}|${row['contractCd'] ?? ''}|${row['shipCd']}`;

  constructor() {
    this.permissions
      .levelOf(CLIENT_SHIPPING_MARKUP_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));

    this.state$
      .pipe(
        startWith(this.state()),
        switchMap((state) => this.refresh$.pipe(startWith(undefined), map(() => state))),
        switchMap((state) => {
          this.loading.set(true);
          this.error.set(null);
          return this.api
            .list({ page: state.page, pageSize: state.pageSize, search: state.search || undefined, sortBy: state.sortBy ?? undefined, desc: state.sortBy ? state.desc : undefined })
            .pipe(
              map((page): ListResult => ({ ok: true, page })),
              catchError((error: unknown) => of<ListResult>({ ok: false, message: problemMessage(toApiProblem(error), 'The shipping markups could not be loaded.') })),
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
    this.search$.next((event.target as HTMLInputElement).value);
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

  actionsFor(): RowActionItem[] {
    return [{ id: 'open', label: this.canUpdate() ? 'Edit' : 'View', icon: this.canUpdate() ? 'edit' : 'view', testId: 'row-open' }];
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    if (id !== 'open') return;
    const key: ClientShippingMarkupKey = { clientId: Number(row['clientId']), contractCd: (row['contractCd'] as string | null) ?? null, shipCd: String(row['shipCd']) };
    this.openForm(this.canUpdate() ? 'edit' : 'view', key);
  }

  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  private openForm(mode: ClientShippingMarkupDialogMode, key?: ClientShippingMarkupKey): void {
    this.dialogs
      .open<ClientShippingMarkupFormDialogResult, ClientShippingMarkupFormDialogData>(ClientShippingMarkupFormDialogComponent, {
        data: { mode, key },
        size: 'lg',
        ariaLabel: mode === 'create' ? 'Add Client Shipping Markup' : 'Client Shipping Markup',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.refresh();
      });
  }

  private updateState(change: Partial<ListState>): void {
    this.state.set({ ...this.state(), ...change });
    this.state$.next(this.state());
  }
}
