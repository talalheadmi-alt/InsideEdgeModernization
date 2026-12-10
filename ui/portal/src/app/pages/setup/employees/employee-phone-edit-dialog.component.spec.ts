import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { EmployeePhone, EmployeePhoneEmployee } from '../employee-phone-numbers/models/employee-phone-numbers.models';
import { DUPLICATE_PHONE_TYPE_MESSAGE, PRIORITY_MESSAGE } from '../employee-phone-numbers/rules/employee-phone-numbers.rules';
import { EmployeePhoneEditDialogComponent, EmployeePhoneEditDialogData, NO_CARRIER } from './employee-phone-edit-dialog.component';
import { EmployeesApiService } from './employees-api.service';

const EMPLOYEE: EmployeePhoneEmployee = {
  employeeId: 7,
  lastName: 'DOE',
  firstName: 'JOHN',
  country: 'US',
  consultantIndicator: 'N',
  activeIndicator: 'Y',
  employeeTypes: 'TECHNICIAN',
  phoneMask: '(000) 000-0000',
  usTerritoryIndicator: 'Y',
};

const PHONE: EmployeePhone = {
  phoneId: 11,
  employeeId: 7,
  typeCode: 'WRK',
  typeDescription: 'Work',
  number: '9495551234',
  extension: '12',
  carrierId: 3,
  carrierName: 'VERIZON',
  priority: 2,
  lastUpdateUserId: 1,
  lastUpdateDate: '2026-01-01T14:05:00',
  rowVersion: 'AAAAAAAAB9E=',
};

describe('EmployeePhoneEditDialogComponent', () => {
  let fixture: ComponentFixture<EmployeePhoneEditDialogComponent>;
  let component: EmployeePhoneEditDialogComponent;
  let api: jasmine.SpyObj<EmployeesApiService>;
  let close: jasmine.Spy;

  function render(overrides: Partial<EmployeePhoneEditDialogData> = {}): void {
    const data: EmployeePhoneEditDialogData = {
      mode: 'create',
      employee: EMPLOYEE,
      phoneTypes: [
        { code: 'WRK', description: 'Work' },
        { code: 'CEL', description: 'Cell' },
      ],
      carriers: [{ carrierId: 3, carrierName: 'VERIZON' }],
      otherTypeCodes: ['CEL'],
      ...overrides,
    };
    TestBed.configureTestingModule({
      imports: [EmployeePhoneEditDialogComponent],
      providers: [
        { provide: EmployeesApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(EmployeePhoneEditDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<EmployeesApiService>('EmployeesApiService', ['createPhone', 'updatePhone']);
    api.createPhone.and.returnValue(of(PHONE));
    api.updatePhone.and.returnValue(of(PHONE));
    close = jasmine.createSpy('close');
  });

  it('requires the type and the number and checks the phone mask of the country (legacy 827)', () => {
    render();
    component.save();
    expect(api.createPhone).not.toHaveBeenCalled();
    expect(component.errorOf('typeCode', 'Type')).toBe('Type is required.');
    expect(component.errorOf('number', 'Phone Number')).toBe('Phone Number is required.');
    component.form.patchValue({ number: '555-1234' });
    expect(component.errorOf('number', 'Phone Number')).toBe('Enter a valid phone number. The format for this country is (000) 000-0000.');
  });

  it('refuses a second number of the same type (legacy 8018) and a priority outside 0 to 255 (legacy 6)', () => {
    render();
    component.setType('CEL');
    expect(component.errorOf('typeCode', 'Type')).toBe(DUPLICATE_PHONE_TYPE_MESSAGE);
    component.form.controls.priority.setValue(300);
    component.form.controls.priority.markAsTouched();
    expect(component.errorOf('priority', 'Priority')).toBe(PRIORITY_MESSAGE);
  });

  it('keeps digits only in the extension and creates the phone under the employee routes', () => {
    render();
    component.setType('WRK');
    component.form.patchValue({ number: '(949) 555-1234', priority: 1 });
    const input = document.createElement('input');
    input.value = '12a-3';
    component.onExtensionInput({ target: input } as unknown as Event);
    expect(component.form.controls.extension.value).toBe('123');
    component.save();
    expect(api.createPhone).toHaveBeenCalledWith(7, { typeCode: 'WRK', number: '(949) 555-1234', extension: '123', carrierId: null, priority: 1 });
    expect(close).toHaveBeenCalledWith({ kind: 'saved', phone: PHONE });
  });

  it('edits with the row version, shows the stored number in the mask and handles a conflict', () => {
    api.updatePhone.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render({ mode: 'edit', phone: PHONE, otherTypeCodes: [] });
    expect(component.form.controls.number.value).toBe('(949) 555-1234');
    expect(component.form.controls.carrier.value).toBe('3');
    component.save();
    expect(api.updatePhone).toHaveBeenCalledWith(7, 11, jasmine.objectContaining({ typeCode: 'WRK', carrierId: 3, rowVersion: PHONE.rowVersion }));
    expect(component.conflict()).toBeTrue();
    component.reload();
    expect(close).toHaveBeenCalledWith({ kind: 'reload' });
    component.setCarrier(NO_CARRIER);
    expect(component.buildPayload().carrierId).toBeNull();
  });

  it('is read-only in view mode', () => {
    render({ mode: 'view', phone: PHONE });
    expect(component.form.disabled).toBeTrue();
    component.save();
    expect(api.updatePhone).not.toHaveBeenCalled();
  });
});
