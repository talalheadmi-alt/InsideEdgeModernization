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
import { MenuDialogMode, MenuFormDialogComponent, MenuFormDialogData, MenuFormDialogResult } from './menu-form-dialog.component';
import { MenusApiService } from '../services/menus-api.service';
import { MENU_MASTER_MENU, MenuMasterDto } from '../models/menus.models';

/** The legacy grid: Menu Id, Parent Name, Menu Name, Display Name, Active, Display. */
export const MENU_COLUMNS: DataTableColumn[] = [
  { key: 'menuId', label: 'Menu Id', kind: 'integer' },
  { key: 'parentMenuName', label: 'Parent Name' },
  { key: 'menuName', label: 'Menu Name' },
  { key: 'displayMenuName', label: 'Display Name' },
  { key: 'activeInd', label: 'Active', kind: 'flag' },
  { key: 'displayInd', label: 'Display', kind: 'flag' },
  { key: 'lastUpdateUserName', label: 'Last Updated By' },
  { key: 'lastUpdateDt', label: 'Last Updated', kind: 'dateTime' },
];

export function filterMenus(menus: MenuMasterDto[], text: string): MenuMasterDto[] {
  const wanted = text.trim().toLowerCase();
  if (!wanted) return menus;
  return menus.filter(
    (m) =>
      String(m.menuId) === wanted ||
      m.menuName.toLowerCase().includes(wanted) ||
      m.displayMenuName.toLowerCase().includes(wanted) ||
      (m.parentMenuName ?? '').toLowerCase().includes(wanted),
  );
}

/** Legacy message 1072 with "menu", plus what usp_security_i_u_menu_operation also removes. */
export function deleteMenuMessage(menu: MenuMasterDto): string {
  return `You are About to Delete a menu, Are you Sure? ${menu.menuName}, its operations and every role's permissions on them will be deleted.`;
}

/**
 * Maintain > System > Security > Menu Master (legacy Security\MenuMaster.cs): the menu items with add, edit and delete.
 * Write actions need the Update permission on "Menu Master".
 */
@Component({
  selector: 'app-menus-list',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, RowActionsMenuComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './menus-list.component.html',
})
export class MenusListComponent {
  private readonly api = inject(MenusApiService);
  private readonly dialogs = inject(DialogService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Menu Master';
  readonly columns = MENU_COLUMNS;
  readonly menus = signal<MenuMasterDto[]>([]);
  readonly searchText = signal('');
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);
  readonly rows = computed(() => filterMenus(this.menus(), this.searchText()) as unknown as Record<string, unknown>[]);
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('menus'));
  readonly rowKey = (row: Record<string, unknown>): string => String(row['menuId']);
  readonly rowClass = (row: Record<string, unknown>): string => (row['activeInd'] === 'N' ? 'text-gray-400 dark:text-gray-500' : '');

  constructor() {
    this.permissions
      .levelOf(MENU_MASTER_MENU)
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
        next: (menus) => this.menus.set(menus),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The menus could not be loaded.')),
      });
  }

  onSearch(event: Event): void {
    this.searchText.set((event.target as HTMLInputElement).value);
  }

  actionsFor(row: Record<string, unknown>): RowActionItem[] {
    if (!this.canUpdate()) return [{ id: 'open', label: 'View', icon: 'view', testId: 'row-open' }];
    const children = Number(row['childCount'] ?? 0);
    return [
      { id: 'open', label: 'Edit', icon: 'edit', testId: 'row-open' },
      { id: 'delete', label: children ? `Delete (has ${children} sub-menus)` : 'Delete', icon: 'delete', tone: 'danger', testId: 'row-delete', disabled: children > 0 },
    ];
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    const menu = this.menus().find((m) => m.menuId === Number(row['menuId']));
    if (!menu) return;
    if (id === 'open') this.openForm(this.canUpdate() ? 'edit' : 'view', menu.menuId);
    if (id === 'delete') this.remove(menu);
  }

  create(): void {
    if (this.canUpdate()) this.openForm('create');
  }

  remove(menu: MenuMasterDto): void {
    if (!this.canUpdate() || menu.childCount > 0) return;
    this.confirmations
      .confirm({ title: 'Delete menu?', message: deleteMenuMessage(menu), confirmLabel: 'Delete', tone: 'danger' })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.delete(menu.menuId)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success('Menu Record Deleted Successfully.');
          this.refresh();
        },
        error: (error: unknown) => this.toasts.error(problemMessage(toApiProblem(error), 'Menu Record Deletion Failed.')),
      });
  }

  private openForm(mode: MenuDialogMode, menuId?: number): void {
    this.dialogs
      .open<MenuFormDialogResult, MenuFormDialogData>(MenuFormDialogComponent, {
        data: { mode, menuId },
        size: 'lg',
        ariaLabel: mode === 'create' ? 'Add Menu' : mode === 'edit' ? 'Edit Menu' : 'View Menu',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.refresh();
      });
  }
}
