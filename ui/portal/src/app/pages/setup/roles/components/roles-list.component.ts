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
import { RoleDialogMode, RoleFormDialogComponent, RoleFormDialogData, RoleFormDialogResult } from './role-form-dialog.component';
import { RolesApiService } from '../services/roles-api.service';
import { ROLE_MASTER_MENU, RoleDto } from '../models/roles.models';

/** The legacy grid columns (Role Id, Role Name, Role Description, Active) plus the audit columns. */
export const ROLE_COLUMNS: DataTableColumn[] = [
  { key: 'roleId', label: 'Role Id', kind: 'integer' },
  { key: 'roleName', label: 'Role Name' },
  { key: 'roleDesc', label: 'Role Description' },
  { key: 'activeInd', label: 'Active', kind: 'flag' },
  { key: 'employeeCount', label: 'Employees', kind: 'integer' },
  { key: 'lastUpdateUserName', label: 'Last Updated By' },
  { key: 'lastUpdateDt', label: 'Last Updated', kind: 'dateTime' },
];

/** Legacy message 1072 with "role", plus what the legacy delete also removes. */
export function deleteRoleMessage(role: RoleDto): string {
  const assigned = role.employeeCount === 1 ? '1 employee is' : `${role.employeeCount} employees are`;
  return `You are About to Delete a role, Are you Sure? ${role.roleName} and its permissions will be deleted` + (role.employeeCount ? `, and ${assigned} removed from it.` : '.');
}

type ListResult = { ok: true; page: PagedResult<RoleDto> } | { ok: false; message: string };

/**
 * Maintain > System > Security > Role Master (legacy Security\RoleMaster.cs): the roles with add, edit and delete.
 * Write actions need the Update permission on "Role Master".
 */
@Component({
  selector: 'app-roles-list',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, PaginationComponent, RowActionsMenuComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './roles-list.component.html',
})
export class RolesListComponent {
  private readonly api = inject(RolesApiService);
  private readonly dialogs = inject(DialogService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Role Master';
  readonly columns = ROLE_COLUMNS;
  readonly result = signal<PagedResult<RoleDto> | null>(null);
  readonly searchText = signal('');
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
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('roles'));
  readonly rowKey = (row: Record<string, unknown>): string => String(row['roleId']);
  readonly rowClass = (row: Record<string, unknown>): string => (row['activeInd'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(ROLE_MASTER_MENU)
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

    const query = computed(() => ({ page: this.page(), pageSize: this.pageSize(), search: this.search() }));
    combineLatest([toObservable(query), this.reload$.pipe(startWith(undefined))])
      .pipe(
        switchMap(([listQuery]) => {
          this.loading.set(true);
          this.error.set(null);
          return this.api.list(listQuery).pipe(
            map((page): ListResult => ({ ok: true, page })),
            catchError((error: unknown) =>
              of<ListResult>({ ok: false, message: problemMessage(toApiProblem(error), 'The roles could not be loaded.') }),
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

  actionsFor(): RowActionItem[] {
    if (!this.canUpdate()) return [{ id: 'open', label: 'View', icon: 'view', testId: 'row-open' }];
    return [
      { id: 'open', label: 'Edit', icon: 'edit', testId: 'row-open' },
      { id: 'delete', label: 'Delete', icon: 'delete', tone: 'danger', testId: 'row-delete' },
    ];
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    const role = this.result()?.items.find((r) => r.roleId === Number(row['roleId']));
    if (!role) return;
    if (id === 'open') this.openForm(this.canUpdate() ? 'edit' : 'view', role.roleId);
    if (id === 'delete') this.remove(role);
  }

  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  /** Legacy Delete: confirm, then remove the role, its permissions and its employee assignments. */
  remove(role: RoleDto): void {
    if (!this.canUpdate()) return;
    this.confirmations
      .confirm({ title: 'Delete role?', message: deleteRoleMessage(role), confirmLabel: 'Delete', tone: 'danger' })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.delete(role.roleId)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success('Role Record Deleted Successfully.');
          this.refresh();
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          this.toasts.error(problemMessage(problem, 'Role Record Deletion Failed.'));
          if (problem.status === 404) this.refresh();
        },
      });
  }

  private openForm(mode: RoleDialogMode, roleId?: number): void {
    this.dialogs
      .open<RoleFormDialogResult, RoleFormDialogData>(RoleFormDialogComponent, {
        data: { mode, roleId },
        size: 'lg',
        ariaLabel: mode === 'create' ? 'Add Role' : mode === 'edit' ? 'Edit Role' : 'View Role',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.refresh();
      });
  }
}
