import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, filter, finalize, of } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { AuthService } from '../../../../core/auth/auth.service';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent, SelectFieldOption } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { RoleEmployeeAssociationApiService } from '../services/role-employee-association-api.service';
import {
  CodeOption,
  ROLE_EMPLOYEE_ASSOCIATION_MENU,
  RoleEmployee,
  RoleEmployeeFilterBy,
  RoleOption,
  SaveRoleEmployeesRequest,
  employeeLabel,
} from '../models/role-employee-association.models';

/** Legacy message 197. */
export const LOSE_CHANGES_MESSAGE = 'Do you want to close this Window and lose changes?';
export const REMOVE_SELF_MESSAGE =
  'You are removing yourself from this role. If it gives you Update on Employee Role Association you could lose the ability to undo this. Save anyway?';

/** What Save sends: the employees moved into and out of the role since it was loaded. */
export function diffMembers(loaded: RoleEmployee[], current: RoleEmployee[]): SaveRoleEmployeesRequest {
  const before = new Set(loaded.map((e) => e.employeeId));
  const after = new Set(current.map((e) => e.employeeId));
  return {
    add: [...after].filter((id) => !before.has(id)),
    remove: [...before].filter((id) => !after.has(id)),
  };
}

function matches(employee: RoleEmployee, text: string): boolean {
  const wanted = text.trim().toLowerCase();
  return !wanted || employeeLabel(employee).toLowerCase().includes(wanted);
}

function byName(a: RoleEmployee, b: RoleEmployee): number {
  return `${a.lastName ?? ''} ${a.firstName ?? ''}`.localeCompare(`${b.lastName ?? ''} ${b.firstName ?? ''}`) || a.employeeId - b.employeeId;
}

/**
 * Maintain > System > Security > Employee Role Association (legacy Security\RoleEmployeeAssociation.cs). Pick a role;
 * the left list has the active employees not in it (optionally of one employee type or title), the right list has the
 * employees in it. Add, Add All, Remove and Remove All move employees; Save stores the moves together; Undo goes back.
 */
@Component({
  selector: 'app-role-employee-association',
  imports: [AlertComponent, ButtonComponent, InputDirective, PageBreadcrumbComponent, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  templateUrl: './role-employee-association.component.html',
})
export class RoleEmployeeAssociationComponent {
  private readonly api = inject(RoleEmployeeAssociationApiService);
  private readonly auth = inject(AuthService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Employee Role Association';
  readonly roles = signal<RoleOption[]>([]);
  readonly roleId = signal<number | null>(null);
  readonly roleName = signal('');
  readonly filterBy = signal<RoleEmployeeFilterBy>('');
  readonly code = signal('');
  readonly types = signal<CodeOption[]>([]);
  readonly titles = signal<CodeOption[]>([]);
  readonly loadedMembers = signal<RoleEmployee[]>([]);
  readonly members = signal<RoleEmployee[]>([]);
  readonly available = signal<RoleEmployee[]>([]);
  readonly loadedAvailable = signal<RoleEmployee[]>([]);
  readonly selectedAvailable = signal<ReadonlySet<number>>(new Set());
  readonly selectedMembers = signal<ReadonlySet<number>>(new Set());
  readonly availableSearch = signal('');
  readonly memberSearch = signal('');
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('role-employee-association'));
  readonly label = employeeLabel;
  readonly roleOptions = computed<SelectFieldOption[]>(() => this.roles().map((r) => ({ value: String(r.roleId), label: r.roleName })));
  readonly filterOptions: SelectFieldOption[] = [
    { value: '', label: 'All active employees' },
    { value: 'type', label: 'Employee Type' },
    { value: 'title', label: 'Employee Title' },
  ];
  readonly codeOptions = computed<SelectFieldOption[]>(() =>
    (this.filterBy() === 'type' ? this.types() : this.filterBy() === 'title' ? this.titles() : []).map((c) => ({ value: c.code, label: `${c.code}--${c.description}` })),
  );
  readonly visibleAvailable = computed(() => this.available().filter((e) => matches(e, this.availableSearch())));
  readonly visibleMembers = computed(() => this.members().filter((e) => matches(e, this.memberSearch())));
  readonly pending = computed(() => diffMembers(this.loadedMembers(), this.members()));
  readonly dirty = computed(() => this.pending().add.length + this.pending().remove.length > 0);

  constructor() {
    this.permissions
      .levelOf(ROLE_EMPLOYEE_ASSOCIATION_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));
    this.api.employeeTypes().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (types) => this.types.set(types), error: () => undefined });
    this.api.employeeTitles().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (titles) => this.titles.set(titles), error: () => undefined });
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

  selectRole(value: string): void {
    const roleId = Number(value);
    if (!roleId || roleId === this.roleId()) return;
    this.confirmLoseChanges().subscribe(() => {
      // Legacy: changing the role clears the filter.
      this.filterBy.set('');
      this.code.set('');
      this.load(roleId);
    });
  }

  setFilterBy(value: string): void {
    const filterBy = (value === 'type' || value === 'title' ? value : '') as RoleEmployeeFilterBy;
    this.confirmLoseChanges().subscribe(() => {
      this.filterBy.set(filterBy);
      // Legacy: the first type or title of the list is picked.
      const first = this.codeOptions()[0]?.value ?? '';
      this.code.set(filterBy ? first : '');
      this.reload();
    });
  }

  setCode(value: string): void {
    this.confirmLoseChanges().subscribe(() => {
      this.code.set(value);
      this.reload();
    });
  }

  toggle(list: 'available' | 'members', employeeId: number): void {
    const target = list === 'available' ? this.selectedAvailable : this.selectedMembers;
    const next = new Set(target());
    if (next.has(employeeId)) next.delete(employeeId);
    else next.add(employeeId);
    target.set(next);
  }

  onSearch(list: 'available' | 'members', event: Event): void {
    (list === 'available' ? this.availableSearch : this.memberSearch).set((event.target as HTMLInputElement).value);
  }

  /** Legacy Add (selected) and Add All (every listed employee). */
  add(all = false): void {
    if (!this.canUpdate()) return;
    const ids = all ? new Set(this.visibleAvailable().map((e) => e.employeeId)) : this.selectedAvailable();
    const moving = this.available().filter((e) => ids.has(e.employeeId));
    this.available.set(this.available().filter((e) => !ids.has(e.employeeId)));
    this.members.set([...this.members(), ...moving].sort(byName));
    this.selectedAvailable.set(new Set());
  }

  /** Legacy Remove (selected) and Remove All. */
  remove(all = false): void {
    if (!this.canUpdate()) return;
    const ids = all ? new Set(this.visibleMembers().map((e) => e.employeeId)) : this.selectedMembers();
    const moving = this.members().filter((e) => ids.has(e.employeeId));
    this.members.set(this.members().filter((e) => !ids.has(e.employeeId)));
    // Inactive members stay out of the left list, like the legacy query.
    this.available.set([...this.available(), ...moving.filter((e) => e.activeIndicator !== 'N')].sort(byName));
    this.selectedMembers.set(new Set());
  }

  undo(): void {
    this.members.set(this.loadedMembers());
    this.available.set(this.loadedAvailable());
    this.selectedAvailable.set(new Set());
    this.selectedMembers.set(new Set());
  }

  save(): void {
    const roleId = this.roleId();
    const body = this.pending();
    if (!roleId || !this.dirty() || !this.canUpdate() || this.saving()) return;
    const me = this.auth.user()?.employeeId;
    const proceed$: Observable<boolean> =
      me !== undefined && body.remove.includes(me)
        ? this.confirmations.confirm({ title: 'Remove yourself?', message: REMOVE_SELF_MESSAGE, confirmLabel: 'Save', tone: 'danger' })
        : of(true);
    proceed$.pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.saving.set(true);
      this.error.set(null);
      this.api
        .save(roleId, body)
        .pipe(
          finalize(() => this.saving.set(false)),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe({
          next: () => {
            // Legacy message 5004 with "Role".
            this.toasts.success('Role Record Saved Successfully.');
            this.reload();
          },
          error: (error: unknown) => this.error.set(this.messageOf(error, "Couldn't Save!.")),
        });
    });
  }

  load(roleId: number): void {
    this.roleId.set(roleId);
    this.reload();
  }

  private reload(): void {
    const roleId = this.roleId();
    if (!roleId) return;
    this.loading.set(true);
    this.error.set(null);
    this.api
      .employees(roleId, this.filterBy(), this.code())
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (data) => {
          this.roleName.set(data.roleName);
          this.loadedMembers.set(data.members);
          this.members.set(data.members);
          this.loadedAvailable.set(data.available);
          this.available.set(data.available);
          this.selectedAvailable.set(new Set());
          this.selectedMembers.set(new Set());
        },
        error: (error: unknown) => this.error.set(this.messageOf(error, 'The employees could not be loaded.')),
      });
  }

  private messageOf(error: unknown, fallback: string): string {
    const problem = toApiProblem(error);
    const messages = Object.values(problem.errors ?? {}).flat();
    return messages.length ? messages.join(' ') : problemMessage(problem, fallback);
  }

  private confirmLoseChanges(): Observable<boolean> {
    if (!this.dirty()) return of(true);
    return this.confirmations.confirm({ title: 'Lose changes?', message: LOSE_CHANGES_MESSAGE, confirmLabel: 'Lose changes', tone: 'danger' }).pipe(filter(Boolean));
  }
}
