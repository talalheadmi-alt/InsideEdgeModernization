import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { RoleFormDialogComponent, RoleFormDialogData } from './role-form-dialog.component';
import { RolesApiService } from './roles-api.service';
import { RoleDto } from './roles.models';

const RECORD: RoleDto = {
  roleId: 2,
  roleName: 'Clerk',
  roleDesc: 'Front office',
  comments: null,
  activeInd: 'Y',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  lastUpdateUserName: '1 - Admin, Sys',
  rowVersion: 'AAAAAAAAB9E=',
  employeeCount: 3,
};

describe('RoleFormDialogComponent', () => {
  let fixture: ComponentFixture<RoleFormDialogComponent>;
  let component: RoleFormDialogComponent;
  let api: jasmine.SpyObj<RolesApiService>;
  let close: jasmine.Spy;

  function render(data: RoleFormDialogData): void {
    TestBed.configureTestingModule({
      imports: [RoleFormDialogComponent],
      providers: [
        { provide: RolesApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(RoleFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<RolesApiService>('RolesApiService', ['get', 'create', 'update']);
    api.get.and.returnValue(of(RECORD));
    api.create.and.returnValue(of(RECORD));
    api.update.and.returnValue(of(RECORD));
    close = jasmine.createSpy('close');
  });

  it('starts a new role with Active unchecked like the legacy Add and requires the name', () => {
    render({ mode: 'create' });
    expect(component.form.controls.activeInd.value).toBe('N');
    component.form.controls.roleName.setValue('   ');
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    expect(component.errorOf('roleName', 'Role Name')).toBe('Role Name is required.');
  });

  it('creates with trimmed values and blanks as null', () => {
    render({ mode: 'create' });
    component.form.patchValue({ roleName: ' Billing ', roleDesc: '  ', comments: ' note ' });
    component.save();
    expect(api.create).toHaveBeenCalledWith({ roleName: 'Billing', roleDesc: null, comments: 'note', activeInd: 'N' });
    expect(close).toHaveBeenCalledWith({ kind: 'saved', record: RECORD });
  });

  it('updates with the row version and shows the legacy conflict message', () => {
    api.update.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render({ mode: 'edit', roleId: 2 });
    component.form.controls.roleName.setValue('Clerks');
    component.save();
    expect(api.update).toHaveBeenCalledWith(2, jasmine.objectContaining({ roleName: 'Clerks', rowVersion: RECORD.rowVersion }));
    expect(component.conflict()).toBeTrue();
  });

  it('puts the duplicate name message on the field', () => {
    api.create.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { roleName: ['This Role Already Exists.'] } } })),
    );
    render({ mode: 'create' });
    component.form.controls.roleName.setValue('Clerk');
    component.save();
    expect(component.errorOf('roleName', 'Role Name')).toBe('This Role Already Exists.');
  });

  it('is read-only without Update', () => {
    render({ mode: 'view', roleId: 2 });
    expect(component.form.disabled).toBeTrue();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('[data-testid="role-save"]')).toBeNull();
    expect(element.querySelector('[data-testid="role-employees"]')!.textContent).toContain('3');
  });
});
