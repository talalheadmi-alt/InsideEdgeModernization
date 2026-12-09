import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { OperationFormDialogComponent, OperationFormDialogData } from './operation-form-dialog.component';
import { OperationsApiService } from './operations-api.service';
import { OperationDto } from './operations.models';

const RECORD: OperationDto = {
  operId: 900,
  menuId: 106,
  menuName: 'Sites',
  operName: 'SiteDelete',
  activeInd: 'Y',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'AAAAAAAAB9E=',
  isMenuOperation: false,
};

describe('OperationFormDialogComponent', () => {
  let fixture: ComponentFixture<OperationFormDialogComponent>;
  let component: OperationFormDialogComponent;
  let api: jasmine.SpyObj<OperationsApiService>;
  let close: jasmine.Spy;

  function render(data: OperationFormDialogData): void {
    TestBed.configureTestingModule({
      imports: [OperationFormDialogComponent],
      providers: [
        { provide: OperationsApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(OperationFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<OperationsApiService>('OperationsApiService', ['get', 'create', 'update', 'menus']);
    api.menus.and.returnValue(of([{ menuId: 106, menuName: 'Sites' }]));
    api.get.and.returnValue(of(RECORD));
    api.create.and.returnValue(of(RECORD));
    api.update.and.returnValue(of(RECORD));
    close = jasmine.createSpy('close');
  });

  it('requires the menu and the operation name (legacy message 1007)', () => {
    render({ mode: 'create' });
    expect(component.form.controls.activeInd.value).toBe('N');
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    expect(component.errorOf('menuId', 'Menu Name')).toBe('Menu Name is required.');
    expect(component.errorOf('operName', 'Operation Name')).toBe('Operation Name is required.');
  });

  it('creates an operation of the chosen menu', () => {
    render({ mode: 'create' });
    component.setMenu('106');
    component.form.patchValue({ operName: ' SiteMerge ', activeInd: 'Y' });
    component.save();
    expect(api.create).toHaveBeenCalledWith({ menuId: 106, operName: 'SiteMerge', activeInd: 'Y' });
  });

  it('only lets the active flag of a menu operation change', () => {
    api.get.and.returnValue(of({ ...RECORD, operName: 'Sites', isMenuOperation: true }));
    render({ mode: 'edit', operId: 900 });
    expect(component.form.controls.operName.disabled).toBeTrue();
    expect(component.form.controls.menuId.disabled).toBeTrue();
    component.form.controls.activeInd.setValue('N');
    component.save();
    expect(api.update).toHaveBeenCalledWith(900, { menuId: 106, operName: 'Sites', activeInd: 'N', rowVersion: RECORD.rowVersion });
  });

  it('shows the duplicate message on the name', () => {
    api.update.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { operName: ['Can not add duplicate record.'] } } })),
    );
    render({ mode: 'edit', operId: 900 });
    component.form.controls.operName.setValue('Other');
    component.save();
    expect(component.errorOf('operName', 'Operation Name')).toBe('Can not add duplicate record.');
  });
});
