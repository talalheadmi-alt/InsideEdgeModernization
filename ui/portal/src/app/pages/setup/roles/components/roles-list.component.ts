import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, finalize, switchMap } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { RowActionItem, RowActionsMenuComponent } from '../../../../shared/components/ui/row-actions-menu/row-actions-menu.component';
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

/** Roles whose id, name or description contain the text (case-insensitive). */
export function filterRoles(roles: RoleDto[], text: string): RoleDto[] {
  const wanted = text.trim().toLowerCase();
  if (!wanted) return roles;
  return roles.filter((r) => String(r.roleId) === wanted || r.roleName.toLowerCase().includes(wanted) || (r.roleDesc ?? '').toLowerCase().includes(wanted));
}

/** Legacy message 1072 with "role", plus what the legacy delete also removes. */
export function deleteRoleMessage(role: RoleDto): string {
  const assigned = role.employeeCount === 1 ? '1 employee is' : `${role.employeeCount} employees are`;
  return `You are About to Delete a role, Are you Sure? ${role.roleName} and its permissions will be deleted` + (role.employeeCount ? `, and ${assigned} removed from it.` : '.');
}

/**
 * Maintain > System > Security > Role Master (legacy Security\RoleMaster.cs): the roles with add, edit and delete.
 * Write actions need the Update permission on "Role Master".
 */
@Component({
  selector: 'app-roles-list',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, RowActionsMenuComponent],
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
  readonly roles = signal<RoleDto[]>([]);
  readonly searchText = signal('');
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);
  readonly rows = computed(() => filterRoles(this.roles(), this.searchText()) as unknown as Record<string, unknown>[]);
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('roles'));
  readonly rowKey = (row: Record<string, unknown>): string => String(row['roleId']);
  readonly rowClass = (row: Record<string, unknown>): string => (row['activeInd'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(ROLE_MASTER_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));
    this.refresh();
  }

  refresh(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api
      .list()
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (roles) => this.roles.set(roles),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The roles could not be loaded.')),
      });
  }

  onSearch(event: Event): void {
    this.searchText.set((event.target as HTMLInputElement).value);
  }

  actionsFor(): RowActionItem[] {
    if (!this.canUpdate()) return [{ id: 'open', label: 'View', icon: 'view', testId: 'row-open' }];
    return [
      { id: 'open', label: 'Edit', icon: 'edit', testId: 'row-open' },
      { id: 'delete', label: 'Delete', icon: 'delete', tone: 'danger', testId: 'row-delete' },
    ];
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    const role = this.roles().find((r) => r.roleId === Number(row['roleId']));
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
