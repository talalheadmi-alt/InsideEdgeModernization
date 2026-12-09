import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject, of, throwError } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { CopyRolesDialogComponent } from './copy-roles-dialog.component';
import { EmployeeRoleDetailsApiService } from './employee-role-details-api.service';
import { EmployeeRoleDetailsComponent } from './employee-role-details.component';
import { EmployeeRoles, NO_ROLE_MESSAGE, RoleMenuNode, buildMenuTree } from './employee-role-details.models';

const EMPLOYEE: EmployeeRoles = {
  employeeId: 7,
  employeeName: 'ADMIN, SYS',
  activeIndicator: 'Y',
  roles: [
    { roleId: 1, roleName: 'Administrator', activeInd: 'Y' },
    { roleId: 2, roleName: 'Clerk', activeInd: 'Y' },
  ],
};

const NODES: RoleMenuNode[] = [
  { menuId: 58, parentMenuId: null, menuName: 'Maintain', displayMenuName: '&Maintain', permission: 'V' },
  { menuId: 149, parentMenuId: 58, menuName: 'System', displayMenuName: 'System', permission: 'V' },
  { menuId: 93, parentMenuId: 149, menuName: 'Role Master', displayMenuName: 'Role Master', permission: 'U' },
  { menuId: 500, parentMenuId: 400, menuName: 'Orphan', displayMenuName: 'Orphan', permission: 'N' },
];

describe('EmployeeRoleDetailsComponent', () => {
  let fixture: ComponentFixture<EmployeeRoleDetailsComponent>;
  let component: EmployeeRoleDetailsComponent;
  let api: jasmine.SpyObj<EmployeeRoleDetailsApiService>;
  let openDialog: jasmine.Spy;
  let level: PermissionLevel;

  function render(): void {
    TestBed.configureTestingModule({
      imports: [EmployeeRoleDetailsComponent],
      providers: [
        provideRouter([]),
        { provide: EmployeeRoleDetailsApiService, useValue: api },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'error']) },
        { provide: NavigationService, useValue: { trailFor: () => [] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
    fixture = TestBed.createComponent(EmployeeRoleDetailsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<EmployeeRoleDetailsApiService>('EmployeeRoleDetailsApiService', ['employee', 'roleMenus', 'searchEmployees', 'copyRoles']);
    api.employee.and.returnValue(of(EMPLOYEE));
    api.roleMenus.and.returnValue(of(NODES));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
  });

  it('builds the legacy tree: top menus and orphans start a branch', () => {
    const tree = buildMenuTree(NODES);
    expect(tree.map((n) => n.menuName)).toEqual(['Maintain', 'Orphan']);
    expect(tree[0].children[0].children[0].menuName).toBe('Role Master');
  });

  it('loads the employee, selects its first role and expands the whole tree', () => {
    render();
    component.loadEmployee(7);
    fixture.detectChanges();
    expect(api.roleMenus).toHaveBeenCalledWith(1);
    component.toggleAll();
    fixture.detectChanges();
    const tree = (fixture.nativeElement as HTMLElement).querySelector('[data-testid="details-tree"]')!;
    expect(tree.textContent).toContain('Role Master');
    expect(tree.querySelector('[data-permission="U"]')!.textContent).toContain('Update');
    expect(component.allExpanded()).toBeTrue();
  });

  it('shows the legacy message for an employee without roles and an invalid id', () => {
    api.employee.and.returnValue(of({ ...EMPLOYEE, roles: [] }));
    render();
    component.loadEmployee(7);
    expect(component.error()).toBe(NO_ROLE_MESSAGE);
    api.employee.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { employeeId: ['Please enter a valid Employee Id.'] } } })),
    );
    component.loadEmployee(404);
    expect(component.error()).toBe('Please enter a valid Employee Id.');
  });

  it('copies roles only with Update', () => {
    render();
    component.loadEmployee(7);
    component.copyRoles();
    expect(openDialog).toHaveBeenCalledWith(CopyRolesDialogComponent, jasmine.objectContaining({ data: { from: EMPLOYEE } }));
    openDialog.calls.reset();
    component.canUpdate.set(false);
    component.copyRoles();
    expect(openDialog).not.toHaveBeenCalled();
  });
});
