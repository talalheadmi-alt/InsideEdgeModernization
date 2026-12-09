import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService, cleanMenuLabel } from '../../../../core/navigation/navigation.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { CopyRolesDialogComponent, CopyRolesDialogData, CopyRolesDialogResult, copiedMessage } from './copy-roles-dialog.component';
import { EmployeePickerComponent } from './employee-picker.component';
import { EmployeeRoleDetailsApiService } from '../services/employee-role-details-api.service';
import { EMPLOYEE_ROLE_DETAILS_MENU, EmployeeRoles, NO_ROLE_MESSAGE, PermissionCode, RoleMenuTreeNode, buildMenuTree } from '../models/employee-role-details.models';

const PERMISSION_LABELS: Record<PermissionCode, string> = { U: 'Update', V: 'View', N: 'None' };

/**
 * Maintain > System > Security > Employee Role Details (legacy Security\EmployeeRoleDetails.cs). Find an employee to list
 * its roles; a role shows its menu tree with the Update / View / None permission of each menu (Expand All / Collapse
 * All). "Copy roles to" adds every role of the employee to another employee (needs Update).
 */
@Component({
  selector: 'app-employee-role-details',
  imports: [AlertComponent, ButtonComponent, EmployeePickerComponent, NgTemplateOutlet, PageBreadcrumbComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  templateUrl: './employee-role-details.component.html',
})
export class EmployeeRoleDetailsComponent {
  private readonly api = inject(EmployeeRoleDetailsApiService);
  private readonly dialogs = inject(DialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Employee Role Details';
  readonly employee = signal<EmployeeRoles | null>(null);
  readonly roleId = signal<number | null>(null);
  readonly tree = signal<RoleMenuTreeNode[]>([]);
  readonly expanded = signal<ReadonlySet<number>>(new Set());
  readonly loading = signal(false);
  readonly treeLoading = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly canUpdate = signal(false);

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('employee-role-details'));
  readonly allExpanded = computed(() => {
    const ids = this.branchIds(this.tree());
    return ids.length > 0 && ids.every((id) => this.expanded().has(id));
  });

  constructor() {
    this.permissions
      .levelOf(EMPLOYEE_ROLE_DETAILS_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));
  }

  label(node: RoleMenuTreeNode): string {
    return cleanMenuLabel(node.displayMenuName || node.menuName);
  }

  permissionLabel(code: PermissionCode): string {
    return PERMISSION_LABELS[code] ?? code;
  }

  loadEmployee(employeeId: number): void {
    this.loading.set(true);
    this.error.set(null);
    this.notice.set(null);
    this.employee.set(null);
    this.roleId.set(null);
    this.tree.set([]);
    this.api
      .employee(employeeId)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (employee) => {
          this.employee.set(employee);
          if (!employee.roles.length) {
            this.error.set(NO_ROLE_MESSAGE);
            return;
          }
          // Legacy: the first role is selected.
          this.selectRole(employee.roles[0].roleId);
        },
        error: (error: unknown) => this.error.set(this.messageOf(error, 'The employee could not be loaded.')),
      });
  }

  selectRole(roleId: number): void {
    this.roleId.set(roleId);
    this.treeLoading.set(true);
    this.expanded.set(new Set());
    this.api
      .roleMenus(roleId)
      .pipe(
        finalize(() => this.treeLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (nodes) => this.tree.set(buildMenuTree(nodes)),
        error: (error: unknown) => {
          this.tree.set([]);
          this.error.set(this.messageOf(error, 'The menus of the role could not be loaded.'));
        },
      });
  }

  toggle(menuId: number): void {
    const next = new Set(this.expanded());
    if (next.has(menuId)) next.delete(menuId);
    else next.add(menuId);
    this.expanded.set(next);
  }

  /** Legacy Expand All / Collapse All. */
  toggleAll(): void {
    this.expanded.set(this.allExpanded() ? new Set() : new Set(this.branchIds(this.tree())));
  }

  /** Legacy Save / Copy To: add this employee's roles to another employee. */
  copyRoles(): void {
    const employee = this.employee();
    if (!employee || !employee.roles.length || !this.canUpdate()) return;
    this.dialogs
      .open<CopyRolesDialogResult, CopyRolesDialogData>(CopyRolesDialogComponent, {
        data: { from: employee },
        size: 'lg',
        ariaLabel: 'Copy roles',
        disableClose: true,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((outcome) => {
        if (outcome?.kind === 'copied') {
          const message = copiedMessage(outcome.result);
          this.notice.set(message);
          this.toasts.success(message);
        }
      });
  }

  private branchIds(nodes: RoleMenuTreeNode[]): number[] {
    return nodes.flatMap((n) => (n.children.length ? [n.menuId, ...this.branchIds(n.children)] : []));
  }

  private messageOf(error: unknown, fallback: string): string {
    const problem = toApiProblem(error);
    const messages = Object.values(problem.errors ?? {}).flat();
    return messages.length ? messages.join(' ') : problemMessage(problem, fallback);
  }
}
