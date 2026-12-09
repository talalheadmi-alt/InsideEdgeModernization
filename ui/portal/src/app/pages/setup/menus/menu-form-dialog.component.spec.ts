import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { MenuFormDialogComponent, MenuFormDialogData, NO_PARENT, menuAndDescendants } from './menu-form-dialog.component';
import { MenusApiService } from './menus-api.service';
import { MenuMasterDto, MenuOption } from './menus.models';

const PARENTS: MenuOption[] = [
  { menuId: 58, menuName: 'Maintain' },
  { menuId: 149, menuName: 'System', parentMenuId: 58 },
  { menuId: 150, menuName: 'Security', parentMenuId: 149 },
];

const RECORD: MenuMasterDto = {
  menuId: 149,
  menuName: 'System',
  displayMenuName: 'System',
  parentMenuId: 58,
  parentMenuName: 'Maintain',
  activeInd: 'Y',
  displayInd: 'Y',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'AAAAAAAAB9E=',
  childCount: 1,
};

describe('MenuFormDialogComponent', () => {
  let fixture: ComponentFixture<MenuFormDialogComponent>;
  let component: MenuFormDialogComponent;
  let api: jasmine.SpyObj<MenusApiService>;
  let close: jasmine.Spy;

  function render(data: MenuFormDialogData): void {
    TestBed.configureTestingModule({
      imports: [MenuFormDialogComponent],
      providers: [
        { provide: MenusApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(MenuFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<MenusApiService>('MenusApiService', ['get', 'create', 'update', 'parents']);
    api.parents.and.returnValue(of(PARENTS));
    api.get.and.returnValue(of(RECORD));
    api.create.and.returnValue(of(RECORD));
    api.update.and.returnValue(of(RECORD));
    close = jasmine.createSpy('close');
  });

  it('starts a new menu with Active and Display unchecked and no parent, and requires both names', () => {
    render({ mode: 'create' });
    expect(component.form.controls.activeInd.value).toBe('N');
    expect(component.form.controls.displayInd.value).toBe('N');
    expect(component.form.controls.parentMenuId.value).toBe(NO_PARENT);
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    expect(component.errorOf('menuName', 'Menu Name')).toBe('Menu Name is required.');
    expect(component.errorOf('displayMenuName', 'Display Name')).toBe('Display Name is required.');
  });

  it('creates with the chosen parent', () => {
    render({ mode: 'create' });
    component.form.patchValue({ menuName: ' Trucks ', displayMenuName: '&Trucks', activeInd: 'Y', displayInd: 'Y' });
    component.setParent('58');
    component.save();
    expect(api.create).toHaveBeenCalledWith({ menuName: 'Trucks', displayMenuName: '&Trucks', menuDesc: null, parentMenuId: 58, activeInd: 'Y', displayInd: 'Y' });
  });

  it('does not offer the menu itself or its sub-menus as parent', () => {
    render({ mode: 'edit', menuId: 149 });
    expect(component.parentOptions().map((o) => o.label)).toEqual(['--', 'Maintain']);
    expect([...menuAndDescendants(PARENTS, 58)].sort()).toEqual([149, 150, 58]);
  });

  it('updates with the row version and shows server field errors', () => {
    api.update.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { menuName: ['The web portal checks permissions by this menu name, so it cannot be renamed.'] } } })),
    );
    render({ mode: 'edit', menuId: 149 });
    component.form.controls.menuName.setValue('Systems');
    component.save();
    expect(api.update).toHaveBeenCalledWith(149, jasmine.objectContaining({ menuName: 'Systems', parentMenuId: 58, rowVersion: RECORD.rowVersion }));
    expect(component.errorOf('menuName', 'Menu Name')).toContain('cannot be renamed');
  });

  it('is read-only without Update', () => {
    render({ mode: 'view', menuId: 149 });
    expect(component.form.disabled).toBeTrue();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="menu-save"]')).toBeNull();
  });
});
