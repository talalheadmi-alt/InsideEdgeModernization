import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, debounceTime, distinctUntilChanged, filter, map, of, startWith, switchMap } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../../core/services/dialog.service';
import { ToastService } from '../../../../../core/services/toast.service';
import { PagedResult } from '../../../../../core/setup/setup.models';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../../shared/components/ui/button/button.component';
import { DataTableColumn, DataTableComponent, DataTableSort } from '../../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../../shared/components/ui/input/input.directive';
import { PaginationComponent } from '../../../../../shared/components/ui/pagination/pagination.component';
import { RowActionItem, RowActionsMenuComponent } from '../../../../../shared/components/ui/row-actions-menu/row-actions-menu.component';
import { SwitchComponent } from '../../../../../shared/components/ui/switch/switch.component';
import { DEFAULT_PAGE_SIZE, PAGE_SIZE_OPTIONS } from '../../../state/setup-list-state';
import { ReportCodeOption, labelOf } from '../../shared/automated-report.shared';
import {
  ClientReceivingDialogMode,
  ClientReceivingFormDialogComponent,
  ClientReceivingFormDialogData,
  ClientReceivingFormDialogResult,
} from './client-receiving-form-dialog.component';
import { ClientReceivingApiService } from '../services/client-receiving-api.service';
import { CLIENT_RECEIVING_DISPLAY_FIELDS, CLIENT_RECEIVING_MENU, ClientReceivingReportDto } from '../models/client-receiving.models';

/** Legacy message 736. */
export const DELETE_ROW_MESSAGE = 'Do you want to delete the selected row?';

export const CLIENT_RECEIVING_COLUMNS: DataTableColumn[] = [
  { key: 'clientId', label: 'Client ID', kind: 'integer' },
  { key: 'clientName', label: 'Client Name' },
  { key: 'subclientId', label: 'Subclient ID' },
  { key: 'contractCd', label: 'Contract Cd' },
  { key: 'toEmail', label: 'To Email' },
  { key: 'bccEmail', label: 'BCC Email' },
  { key: 'rptFreqText', label: 'Report Frequency' },
  { key: 'rptFormat', label: 'Report Format' },
  { key: 'activeInd', label: 'Active?', kind: 'flag' },
  { key: 'lastUpdateUserName', label: 'Last Update By' },
  { key: 'lastUpdateDt', label: 'Last Update Dt', kind: 'dateTime' },
].map((column) => ({
  ...column,
  sortable: !(CLIENT_RECEIVING_DISPLAY_FIELDS as readonly string[]).includes(column.key) && column.key !== 'rptFreqText',
})) as DataTableColumn[];

type ListResult = { ok: true; page: PagedResult<ClientReceivingReportDto> } | { ok: false; message: string };

interface ListState {
  page: number;
  pageSize: number;
  search: string;
  sortBy: string | null;
  desc: boolean;
  includeInactive: boolean;
}

/** Maintain > Automated Reports > Client Receiving Report: the subscriptions with add/edit and delete (legacy had Delete). */
@Component({
  selector: 'app-client-receiving-list',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, PaginationComponent, RowActionsMenuComponent, SwitchComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './client-receiving-list.component.html',
})
export class ClientReceivingListComponent {
  private readonly api = inject(ClientReceivingApiService);
  private readonly dialogs = inject(DialogService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh$ = new Subject<void>();
  private readonly search$ = new Subject<string>();

  readonly title = 'Client Receiving Report';
  readonly columns = CLIENT_RECEIVING_COLUMNS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly state = signal<ListState>({ page: 1, pageSize: DEFAULT_PAGE_SIZE, search: '', sortBy: null, desc: false, includeInactive: true });
  readonly result = signal<PagedResult<ClientReceivingReportDto> | null>(null);
  readonly frequencies = signal<ReportCodeOption[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);
  readonly rows = computed(() =>
    (this.result()?.items ?? []).map((row) => ({
      ...row,
      rptFreqText: labelOf(this.frequencies(), (f) => f.value === row.rptFreq?.trim(), row.rptFreq),
    })) as unknown as Record<string, unknown>[],
  );
  readonly sort = computed<DataTableSort | null>(() => {
    const state = this.state();
    return state.sortBy ? { key: state.sortBy, direction: state.desc ? 'desc' : 'asc' } : null;
  });
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('automated-reports/client-receiving'));
  readonly rowKey = (row: Record<string, unknown>): string => String(row['recordId']);
  readonly rowClass = (row: Record<string, unknown>): string => (row['activeInd'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  private readonly state$ = new Subject<ListState>();

  constructor() {
    this.permissions
      .levelOf(CLIENT_RECEIVING_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));
    this.api
      .frequencies()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (list) => this.frequencies.set(list), error: () => undefined });

    this.state$
      .pipe(
        startWith(this.state()),
        switchMap((state) => this.refresh$.pipe(startWith(undefined), map(() => state))),
        switchMap((state) => {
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
              catchError((error: unknown) => of<ListResult>({ ok: false, message: problemMessage(toApiProblem(error), 'The reports could not be loaded.') })),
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

  onActiveOnlyChange(activeOnly: boolean): void {
    this.updateState({ includeInactive: !activeOnly, page: 1 });
  }

  refresh(): void {
    this.refresh$.next();
  }

  actionsFor(): RowActionItem[] {
    const open: RowActionItem = { id: 'open', label: this.canUpdate() ? 'Edit' : 'View', icon: this.canUpdate() ? 'edit' : 'view', testId: 'row-open' };
    return this.canUpdate() ? [open, { id: 'delete', label: 'Delete', icon: 'delete', tone: 'danger', testId: 'row-delete' }] : [open];
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    if (id === 'open') this.openForm(this.canUpdate() ? 'edit' : 'view', Number(row['recordId']));
    else if (id === 'delete' && this.canUpdate()) this.delete(Number(row['recordId']), String(row['rowVersion'] ?? ''));
  }

  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  private delete(recordId: number, rowVersion: string): void {
    this.confirmations
      .confirm({ title: 'Delete report?', message: DELETE_ROW_MESSAGE, confirmLabel: 'Yes', cancelLabel: 'No', tone: 'danger' })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.delete(recordId, rowVersion)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success('Record deleted.');
          this.refresh();
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          this.toasts.error(
            problem.code === ProblemCodes.concurrencyConflict
              ? 'This report was changed by another user. Refresh the list and try again.'
              : problemMessage(problem, 'The report could not be deleted.'),
          );
          this.refresh();
        },
      });
  }

  private openForm(mode: ClientReceivingDialogMode, recordId?: number): void {
    this.dialogs
      .open<ClientReceivingFormDialogResult, ClientReceivingFormDialogData>(ClientReceivingFormDialogComponent, {
        data: { mode, recordId },
        size: 'xl',
        ariaLabel: mode === 'create' ? 'Add Client Receiving Report' : 'Client Receiving Report',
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
