import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { catchError, combineLatest, debounceTime, distinctUntilChanged, filter, map, of, startWith, Subject, switchMap } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { PagedResult } from '../../../../core/setup/setup.models';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { PaginationComponent } from '../../../../shared/components/ui/pagination/pagination.component';
import { RowActionItem, RowActionsMenuComponent } from '../../../../shared/components/ui/row-actions-menu/row-actions-menu.component';
import { DEFAULT_PAGE_SIZE, PAGE_SIZE_OPTIONS } from '../../state/setup-list-state';
import { OperationDialogMode, OperationFormDialogComponent, OperationFormDialogData, OperationFormDialogResult } from './operation-form-dialog.component';
import { OperationsApiService } from '../services/operations-api.service';
import { OPERATIONS_MASTER_MENU, OperationDto } from '../models/operations.models';

/** The legacy grid: Oper Id, Menu Name, Oper Name, Active. */
export const OPERATION_COLUMNS: DataTableColumn[] = [
  { key: 'operId', label: 'Oper Id', kind: 'integer' },
  { key: 'menuName', label: 'Menu Name' },
  { key: 'operName', label: 'Oper Name' },
  { key: 'activeInd', label: 'Active', kind: 'flag' },
  { key: 'lastUpdateUserName', label: 'Last Updated By' },
  { key: 'lastUpdateDt', label: 'Last Updated', kind: 'dateTime' },
];

type ListResult = { ok: true; page: PagedResult<OperationDto> } | { ok: false; message: string };

/**
 * Maintain > System > Security > Operations Master (legacy Security\OperationMaster.cs): the operations of the menus
 * with add, edit and delete. Write actions need the Update permission on "Operations Master".
 */
@Component({
  selector: 'app-operations-list',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, PaginationComponent, RowActionsMenuComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './operations-list.component.html',
})
export class OperationsListComponent {
  private readonly api = inject(OperationsApiService);
  private readonly dialogs = inject(DialogService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Operations Master';
  readonly columns = OPERATION_COLUMNS;
  readonly result = signal<PagedResult<OperationDto> | null>(null);
  readonly searchText = signal('');
  /** The legacy grid lists the menus' own operations too. */
  readonly showMenuOperations = signal(true);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly page = signal(1);
  readonly pageSize = signal(DEFAULT_PAGE_SIZE);
  readonly rows = computed(() => (this.result()?.items ?? []) as unknown as Record<string, unknown>[]);
  /** The search sent to the API: the box's text once typing stops. */
  private readonly search = signal('');
  private readonly search$ = new Subject<string>();
  private readonly reload$ = new Subject<void>();
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('operations'));
  readonly rowKey = (row: Record<string, unknown>): string => String(row['operId']);
  readonly rowClass = (row: Record<string, unknown>): string => (row['activeInd'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(OPERATIONS_MASTER_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));

    this.search$
      .pipe(
        debounceTime(300),
        map((text) => text.trim()),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((search) => {
        this.search.set(search);
        this.page.set(1);
      });

    const query = computed(() => ({ page: this.page(), pageSize: this.pageSize(), search: this.search(), menuOperations: this.showMenuOperations() }));
    combineLatest([toObservable(query), this.reload$.pipe(startWith(undefined))])
      .pipe(
        switchMap(([listQuery]) => {
          this.loading.set(true);
          this.error.set(null);
          return this.api.list(listQuery).pipe(
            map((page): ListResult => ({ ok: true, page })),
            catchError((error: unknown) =>
              of<ListResult>({ ok: false, message: problemMessage(toApiProblem(error), 'The operations could not be loaded.') }),
            ),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        this.loading.set(false);
        if (!result.ok) {
          this.error.set(result.message);
          return;
        }
        this.result.set(result.page);
        // The page is past the end (rows were removed): go to the last page.
        const { items, page, pageSize, totalCount } = result.page;
        if (!items.length && totalCount > 0 && page > 1) this.page.set(Math.ceil(totalCount / pageSize));
      });
  }

  refresh(): void {
    this.reload$.next();
  }

  onSearch(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.searchText.set(text);
    this.search$.next(text);
  }

  onPageChange(page: number): void {
    this.page.set(page);
  }

  onPageSizeChange(pageSize: number): void {
    this.pageSize.set(pageSize);
    this.page.set(1);
  }

  onShowMenuOperations(event: Event): void {
    this.showMenuOperations.set((event.target as HTMLInputElement).checked);
    this.page.set(1);
  }

  actionsFor(row: Record<string, unknown>): RowActionItem[] {
    if (!this.canUpdate()) return [{ id: 'open', label: 'View', icon: 'view', testId: 'row-open' }];
    const own = row['isMenuOperation'] === true;
    return [
      { id: 'open', label: 'Edit', icon: 'edit', testId: 'row-open' },
      { id: 'delete', label: own ? 'Delete (in Menu Master)' : 'Delete', icon: 'delete', tone: 'danger', testId: 'row-delete', disabled: own },
    ];
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    const operation = this.result()?.items.find((o) => o.operId === Number(row['operId']));
    if (!operation) return;
    if (id === 'open') this.openForm(this.canUpdate() ? 'edit' : 'view', operation.operId);
    if (id === 'delete') this.remove(operation);
  }

  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  /** Legacy Delete (message 1072 with "operation"): the operation and every role's permission on it. */
  remove(operation: OperationDto): void {
    if (!this.canUpdate() || operation.isMenuOperation) return;
    this.confirmations
      .confirm({
        title: 'Delete operation?',
        message: `You are About to Delete a operation, Are you Sure? ${operation.operName} and every role's permission on it will be deleted.`,
        confirmLabel: 'Delete',
        tone: 'danger',
      })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.delete(operation.operId)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success('Operation Record Deleted Successfully.');
          this.refresh();
        },
        error: (error: unknown) => this.toasts.error(problemMessage(toApiProblem(error), 'Operation Record Deletion Failed.')),
      });
  }

  private openForm(mode: OperationDialogMode, operId?: number): void {
    this.dialogs
      .open<OperationFormDialogResult, OperationFormDialogData>(OperationFormDialogComponent, {
        data: { mode, operId },
        size: 'lg',
        ariaLabel: mode === 'create' ? 'Add Operation' : mode === 'edit' ? 'Edit Operation' : 'View Operation',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.refresh();
      });
  }
}
