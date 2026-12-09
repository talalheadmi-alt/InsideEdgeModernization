import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { RoleFormDialogComponent } from './role-form-dialog.component';
import { RolesApiService } from './roles-api.service';
import { RolesListComponent, deleteRoleMessage, filterRoles } from './roles-list.component';
import { RoleDto } from './roles.models';

function role(overrides: Partial<RoleDto>): RoleDto {
  return {
    roleId: 1,
    roleName: 'Accounting',
    activeInd: 'Y',
    lastUpdateUserId: 1,
    lastUpdateDt: '2024-12-25T14:05:00',
    rowVersion: 'rv',
    employeeCount: 2,
    ...overrides,
  };
}

describe('RolesListComponent', () => {
  let level: PermissionLevel;
  let openDialog: jasmine.Spy;
  let confirm: jasmine.Spy;
  let api: jasmine.SpyObj<RolesApiService>;

  async function render(): Promise<{ harness: RouterTestingHarness; element: HTMLElement; component: RolesListComponent }> {
    const harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/setup/roles', RolesListComponent);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement, component };
  }

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<RolesApiService>('RolesApiService', ['list', 'delete']);
    api.list.and.returnValue(of([role({}), role({ roleId: 2, roleName: 'Clerk', activeInd: 'N', employeeCount: 0 })]));
    api.delete.and.returnValue(of(undefined));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/roles', component: RolesListComponent }]),
        { provide: RolesApiService, useValue: api },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'error']) },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('lists the roles with the legacy captions', async () => {
    const { element } = await render();
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toContain('Role Name');
    expect(headers).toContain('Role Description');
    expect(element.textContent).toContain('Clerk');
  });

  it('searches by id, name or description', () => {
    const roles = [role({}), role({ roleId: 2, roleName: 'Clerk', roleDesc: 'Front office' })];
    expect(filterRoles(roles, 'front').map((r) => r.roleId)).toEqual([2]);
    expect(filterRoles(roles, '1').map((r) => r.roleId)).toEqual([1]);
    expect(filterRoles(roles, '').length).toBe(2);
  });

  it('adds, edits and deletes with Update; the delete warns about the assigned employees', async () => {
    const { element, component } = await render();
    element.querySelector<HTMLButtonElement>('[data-testid="roles-add"]')!.click();
    expect(openDialog).toHaveBeenCalledWith(RoleFormDialogComponent, jasmine.objectContaining({ data: { mode: 'create', roleId: undefined } }));
    component.onRowAction('open', { roleId: 1 });
    expect(openDialog).toHaveBeenCalledWith(RoleFormDialogComponent, jasmine.objectContaining({ data: { mode: 'edit', roleId: 1 } }));
    component.onRowAction('delete', { roleId: 1 });
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: deleteRoleMessage(role({})) }));
    expect(deleteRoleMessage(role({}))).toContain('2 employees are removed from it');
    expect(api.delete).toHaveBeenCalledWith(1);
  });

  it('is read-only with View only', async () => {
    level = 'View';
    const { element, component } = await render();
    expect(element.querySelector('[data-testid="roles-add"]')).toBeNull();
    expect(component.actionsFor().map((a) => a.label)).toEqual(['View']);
    component.remove(role({}));
    expect(confirm).not.toHaveBeenCalled();
  });
});
