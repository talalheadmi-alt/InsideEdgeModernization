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
import { MenuFormDialogComponent } from './menu-form-dialog.component';
import { MenusApiService } from './menus-api.service';
import { MenusListComponent, filterMenus } from './menus-list.component';
import { MenuMasterDto } from './menus.models';

function menu(overrides: Partial<MenuMasterDto>): MenuMasterDto {
  return {
    menuId: 150,
    menuName: 'Security',
    displayMenuName: 'Security',
    parentMenuId: 149,
    parentMenuName: 'System',
    activeInd: 'Y',
    displayInd: 'Y',
    lastUpdateUserId: 1,
    lastUpdateDt: '2024-12-25T14:05:00',
    rowVersion: 'rv',
    childCount: 7,
    ...overrides,
  };
}

describe('MenusListComponent', () => {
  let level: PermissionLevel;
  let openDialog: jasmine.Spy;
  let confirm: jasmine.Spy;
  let api: jasmine.SpyObj<MenusApiService>;

  async function render(): Promise<{ element: HTMLElement; component: MenusListComponent }> {
    const harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/setup/menus', MenusListComponent);
    harness.detectChanges();
    return { element: harness.routeNativeElement as HTMLElement, component };
  }

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<MenusApiService>('MenusApiService', ['list', 'delete']);
    api.list.and.returnValue(of([menu({}), menu({ menuId: 93, menuName: 'Role Master', displayMenuName: 'Role Master', parentMenuId: 150, parentMenuName: 'Security', childCount: 0 })]));
    api.delete.and.returnValue(of(undefined));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/menus', component: MenusListComponent }]),
        { provide: MenusApiService, useValue: api },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'error']) },
        { provide: NavigationService, useValue: { trailFor: () => [] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('shows the legacy columns', async () => {
    const { element } = await render();
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(jasmine.arrayContaining(['Menu Id', 'Parent Name', 'Menu Name', 'Display Name', 'Active', 'Display']));
  });

  it('searches by parent name too', () => {
    expect(filterMenus([menu({}), menu({ menuId: 1, menuName: 'Maintain', parentMenuName: null })], 'system').map((m) => m.menuId)).toEqual([150]);
  });

  it('blocks deleting a menu with sub-menus and deletes the others after a confirmation', async () => {
    const { component } = await render();
    expect(component.actionsFor({ childCount: 7 }).find((a) => a.id === 'delete')!.disabled).toBeTrue();
    component.onRowAction('delete', { menuId: 150 });
    expect(confirm).not.toHaveBeenCalled();
    component.onRowAction('delete', { menuId: 93 });
    expect(api.delete).toHaveBeenCalledWith(93);
  });

  it('opens the dialog read-only without Update', async () => {
    level = 'View';
    const { element, component } = await render();
    expect(element.querySelector('[data-testid="menus-add"]')).toBeNull();
    component.onRowAction('open', { menuId: 93 });
    expect(openDialog).toHaveBeenCalledWith(MenuFormDialogComponent, jasmine.objectContaining({ data: { mode: 'view', menuId: 93 } }));
  });
});
