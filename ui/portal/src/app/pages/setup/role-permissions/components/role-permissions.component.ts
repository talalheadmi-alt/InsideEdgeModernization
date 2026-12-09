import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, filter, finalize, of } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService, cleanMenuLabel } from '../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent, SelectFieldOption } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { RolePermissionsApiService } from '../services/role-permissions-api.service';
import { ASSIGN_PERMISSION_MENU, PERMISSION_CODES, PermissionCode, RoleOption, RolePermissionChange, RolePermissionRow, RolePermissions } from '../models/role-permissions.models';

/** Legacy message 197. */
export const LOSE_CHANGES_MESSAGE = 'Do you want to close this Window and lose changes?';
/** Shown before saving a change that lowers anyone's Update on this screen (the API also refuses to lock you out). */
export const OWN_ACCESS_MESSAGE =
  'This save lowers the permission on Assign Permission (this screen). If you hold this role you may lose the ability to change permissions. Save anyway?';

/** "Maintain > System > Security" for a menu row, from the parent ids of the rows. */
export function menuPath(row: RolePermissionRow, byId: ReadonlyMap<number, RolePermissionRow>): string {
  const names: string[] = [];
  const seen = new Set<number>();
  let parent = row.parentMenuId ?? 0;
  while (parent && !seen.has(parent) && byId.has(parent)) {
    seen.add(parent);
    const next = byId.get(parent)!;
    names.unshift(cleanMenuLabel(next.displayMenuName || next.menuName));
    parent = next.parentMenuId ?? 0;
  }
  return names.join(' > ');
}

/** The changed rows of the screen, ready for the API. */
export function changesOf(rows: RolePermissionRow[], edits: ReadonlyMap<number, PermissionCode>): RolePermissionChange[] {
  return rows
    .filter((row) => edits.has(row.operId) && edits.get(row.operId) !== row.permission)
    .map((row) => ({ operId: row.operId, permission: edits.get(row.operId)!, rowVersion: row.rowVersion }));
}

/**
 * Maintain > System > Security > Role Permissions (legacy Security\Operations.cs "Assign Permissions"). Pick a role; the
 * menu grid sets Update/View/None per menu, and for a menu with View or Update the operation grid sets its other
 * operations. "Set all" applies one level to the whole grid like the legacy radio buttons. Save sends the changed rows
 * together; Undo goes back to what was loaded.
 */
@Component({
  selector: 'app-role-permissions',
  imports: [AlertComponent, ButtonComponent, InputDirective, PageBreadcrumbComponent, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  templateUrl: './role-permissions.component.html',
})
export class RolePermissionsComponent {
  private readonly api = inject(RolePermissionsApiService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Role Permissions';
  readonly codes = PERMISSION_CODES;
  readonly roles = signal<RoleOption[]>([]);
  readonly roleId = signal<number | null>(null);
  readonly data = signal<RolePermissions | null>(null);
  readonly edits = signal<ReadonlyMap<number, PermissionCode>>(new Map());
  readonly selectedMenuId = signal<number | null>(null);
  readonly menuSearch = signal('');
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('role-permissions'));
  readonly roleOptions = computed<SelectFieldOption[]>(() =>
    this.roles().map((r) => ({ value: String(r.roleId), label: r.activeInd === 'N' ? `${r.roleName} (inactive)` : r.roleName })),
  );
  private readonly menusById = computed(() => new Map((this.data()?.menus ?? []).map((m) => [m.menuId, m])));
  readonly menuRows = computed(() => {
    const wanted = this.menuSearch().trim().toLowerCase();
    const byId = this.menusById();
    return (this.data()?.menus ?? [])
      .map((row) => ({ row, path: menuPath(row, byId) }))
      .filter(({ row, path }) => !wanted || row.menuName.toLowerCase().includes(wanted) || path.toLowerCase().includes(wanted) || String(row.menuId) === wanted);
  });
  readonly selectedMenu = computed(() => (this.data()?.menus ?? []).find((m) => m.menuId === this.selectedMenuId()) ?? null);
  /** Legacy: the operation grid is filled only when the selected menu has Update or View. */
  readonly operationRows = computed(() => {
    const menu = this.selectedMenu();
    if (!menu || this.levelOf(menu) === 'N') return [];
    return (this.data()?.operations ?? []).filter((o) => o.menuId === menu.menuId);
  });
  readonly changes = computed(() => changesOf([...(this.data()?.menus ?? []), ...(this.data()?.operations ?? [])], this.edits()));
  readonly dirty = computed(() => this.changes().length > 0);

  constructor() {
    this.permissions
      .levelOf(ASSIGN_PERMISSION_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));
    this.api
      .roles()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (roles) => {
          this.roles.set(roles);
          // Legacy: the first role is selected when the screen opens.
          if (roles.length) this.load(roles[0].roleId);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The roles could not be loaded.')),
      });
  }

  levelOf(row: RolePermissionRow): PermissionCode {
    return this.edits().get(row.operId) ?? row.permission;
  }

  isChanged(row: RolePermissionRow): boolean {
    return this.levelOf(row) !== row.permission;
  }

  selectRole(value: string): void {
    const roleId = Number(value);
    if (!roleId || roleId === this.roleId()) return;
    this.confirmLoseChanges().subscribe(() => this.load(roleId));
  }

  selectMenu(menuId: number): void {
    this.selectedMenuId.set(menuId);
  }

  onMenuSearch(event: Event): void {
    this.menuSearch.set((event.target as HTMLInputElement).value);
  }

  set(row: RolePermissionRow, code: PermissionCode): void {
    if (!this.canUpdate()) return;
    const edits = new Map(this.edits());
    if (code === row.permission) edits.delete(row.operId);
    else edits.set(row.operId, code);
    this.edits.set(edits);
  }

  /** The legacy "Update / View / None" radio buttons above each grid. */
  setAll(grid: 'menus' | 'operations', code: PermissionCode): void {
    if (!this.canUpdate()) return;
    const rows = grid === 'menus' ? this.menuRows().map((m) => m.row) : this.operationRows();
    const edits = new Map(this.edits());
    for (const row of rows) {
      if (code === row.permission) edits.delete(row.operId);
      else edits.set(row.operId, code);
    }
    this.edits.set(edits);
  }

  undo(): void {
    this.edits.set(new Map());
  }

  save(): void {
    const roleId = this.roleId();
    const changes = this.changes();
    if (!roleId || !changes.length || !this.canUpdate() || this.saving()) return;
    const lowersSecurity = (this.data()?.menus ?? []).some(
      (m) => m.menuName.trim().toLowerCase() === ASSIGN_PERMISSION_MENU.toLowerCase() && m.permission === 'U' && this.levelOf(m) !== 'U',
    );
    const proceed$: Observable<boolean> = lowersSecurity
      ? this.confirmations.confirm({ title: 'Change your own access?', message: OWN_ACCESS_MESSAGE, confirmLabel: 'Save', tone: 'danger' })
      : of(true);
    proceed$.pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef)).subscribe(() => this.send(roleId, changes));
  }

  private send(roleId: number, changes: RolePermissionChange[]): void {
    this.saving.set(true);
    this.error.set(null);
    this.api
      .save(roleId, changes)
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          // Legacy message 5004 with "Permission".
          this.toasts.success('Permission Record Saved Successfully.');
          this.load(roleId);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          this.error.set(
            problem.code === ProblemCodes.concurrencyConflict
              ? 'The data has been updated by other user. Please reload the data.'
              : problemMessage(problem, "Couldn't Save!."),
          );
        },
      });
  }

  load(roleId: number): void {
    this.roleId.set(roleId);
    this.loading.set(true);
    this.error.set(null);
    this.api
      .get(roleId)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (data) => {
          const keep = this.selectedMenuId();
          this.data.set(data);
          this.edits.set(new Map());
          this.selectedMenuId.set(data.menus.some((m) => m.menuId === keep) ? keep : (data.menus[0]?.menuId ?? null));
        },
        error: (error: unknown) => {
          this.data.set(null);
          this.error.set(problemMessage(toApiProblem(error), 'The permissions could not be loaded.'));
        },
      });
  }

  private confirmLoseChanges(): Observable<boolean> {
    if (!this.dirty()) return of(true);
    return this.confirmations.confirm({ title: 'Lose changes?', message: LOSE_CHANGES_MESSAGE, confirmLabel: 'Lose changes', tone: 'danger' }).pipe(filter(Boolean));
  }
}
