import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { RolePermissionsApiService } from './role-permissions-api.service';
import { OWN_ACCESS_MESSAGE, RolePermissionsComponent, changesOf, menuPath } from './role-permissions.component';
import { RolePermissionRow, RolePermissions } from './role-permissions.models';

function row(operId: number, menuId: number, menuName: string, permission: 'U' | 'V' | 'N', overrides: Partial<RolePermissionRow> = {}): RolePermissionRow {
  return { operId, menuId, menuName, displayMenuName: menuName, operName: menuName, permission, rowVersion: `rv${operId}`, ...overrides };
}

const DATA: RolePermissions = {
  roleId: 1,
  roleName: 'Administrator',
  menus: [
    row(30, 3, 'Assign Permission', 'U', { parentMenuId: 150 }),
    row(1500, 150, 'Security', 'U', { displayMenuName: '&Security' }),
    row(1060, 106, 'Sites', 'N'),
  ],
  operations: [row(900, 106, 'Sites', 'N', { operName: 'SiteDelete' }), row(901, 106, 'Sites', 'V', { operName: 'SiteMerge' })],
};

describe('RolePermissionsComponent', () => {
  let fixture: ComponentFixture<RolePermissionsComponent>;
  let component: RolePermissionsComponent;
  let api: jasmine.SpyObj<RolePermissionsApiService>;
  let confirm: jasmine.Spy;
  let level: PermissionLevel;

  function render(): void {
    TestBed.configureTestingModule({
      imports: [RolePermissionsComponent],
      providers: [
        provideRouter([]),
        { provide: RolePermissionsApiService, useValue: api },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'error']) },
        { provide: NavigationService, useValue: { trailFor: () => [] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
    fixture = TestBed.createComponent(RolePermissionsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<RolePermissionsApiService>('RolePermissionsApiService', ['roles', 'get', 'save']);
    api.roles.and.returnValue(of([{ roleId: 1, roleName: 'Administrator', activeInd: 'Y' }, { roleId: 2, roleName: 'Clerk', activeInd: 'Y' }]));
    api.get.and.returnValue(of(DATA));
    api.save.and.returnValue(of({ updated: 1 }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
  });

  it('opens the first role like the legacy screen and shows the menu path', () => {
    render();
    expect(api.get).toHaveBeenCalledWith(1);
    expect(component.menuRows().map((m) => m.path)).toEqual(['Security', '', '']);
    const byId = new Map(DATA.menus.map((m) => [m.menuId, m]));
    expect(menuPath(DATA.menus[0], byId)).toBe('Security');
  });

  it('shows the operations only for a menu with View or Update', () => {
    render();
    component.selectMenu(106);
    expect(component.operationRows()).toEqual([]);
    component.set(DATA.menus[2], 'V');
    expect(component.operationRows().map((o) => o.operName)).toEqual(['SiteDelete', 'SiteMerge']);
  });

  it('sends only the changed rows with their row versions; Set all and Undo work on the grid', () => {
    render();
    component.selectMenu(106);
    component.set(DATA.menus[2], 'U');
    component.setAll('operations', 'V');
    expect(component.changes()).toEqual([
      { operId: 1060, permission: 'U', rowVersion: 'rv1060' },
      { operId: 900, permission: 'V', rowVersion: 'rv900' },
    ]);
    const sent = component.changes();
    component.save();
    expect(confirm).not.toHaveBeenCalled();
    expect(api.save).toHaveBeenCalledWith(1, sent);
    component.set(DATA.menus[2], 'V');
    component.undo();
    expect(component.dirty()).toBeFalse();
    expect(changesOf(DATA.menus, new Map([[30, 'U']]))).toEqual([]);
  });

  it('asks before lowering the permission on Assign Permission (no legacy guard; the API refuses a self-lockout)', () => {
    confirm.and.returnValue(of(false));
    render();
    component.set(DATA.menus[0], 'V');
    component.save();
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: OWN_ACCESS_MESSAGE }));
    expect(api.save).not.toHaveBeenCalled();
  });

  it('is read-only with View only', () => {
    level = 'View';
    render();
    component.set(DATA.menus[2], 'U');
    component.setAll('menus', 'U');
    expect(component.dirty()).toBeFalse();
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="save"]')).toBeNull();
  });
});
