import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { EmployeePhoneFormDialogComponent, EmployeePhoneFormDialogData, NO_CARRIER } from './employee-phone-form-dialog.component';
import { EmployeePhoneNumbersApiService } from './employee-phone-numbers-api.service';
import { EmployeePhone, EmployeePhoneEmployee } from './employee-phone-numbers.models';
import { DUPLICATE_PHONE_TYPE_MESSAGE, PRIORITY_MESSAGE } from './employee-phone-numbers.rules';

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

describe('EmployeePhoneFormDialogComponent', () => {
  let fixture: ComponentFixture<EmployeePhoneFormDialogComponent>;
  let component: EmployeePhoneFormDialogComponent;
  let api: jasmine.SpyObj<EmployeePhoneNumbersApiService>;
  let close: jasmine.Spy;

  function render(overrides: Partial<EmployeePhoneFormDialogData> = {}): void {
    const data: EmployeePhoneFormDialogData = {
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
      imports: [EmployeePhoneFormDialogComponent],
      providers: [
        { provide: EmployeePhoneNumbersApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(EmployeePhoneFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<EmployeePhoneNumbersApiService>('EmployeePhoneNumbersApiService', ['create', 'update']);
    api.create.and.returnValue(of(PHONE));
    api.update.and.returnValue(of(PHONE));
    close = jasmine.createSpy('close');
  });

  it('requires the phone type and the number', () => {
    render();
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    expect(component.errorOf('typeCode', 'Phone Type')).toBe('Phone Type is required.');
    expect(component.errorOf('number', 'Phone#')).toBe('Phone# is required.');
  });

  it('checks the number against the phone mask of the country of the employee', () => {
    render();
    component.form.patchValue({ number: '555-1234' });
    component.form.controls.number.markAsTouched();
    expect(component.errorOf('number', 'Phone#')).toBe('Enter a valid phone number. The format for this country is (000) 000-0000.');
    component.form.patchValue({ number: '(949) 555-1234' });
    expect(component.errorOf('number', 'Phone#')).toBeNull();
  });

  it('refuses a second number of the same type', () => {
    render();
    component.setType('CEL');
    expect(component.errorOf('typeCode', 'Phone Type')).toBe(DUPLICATE_PHONE_TYPE_MESSAGE);
    component.setType('WRK');
    expect(component.errorOf('typeCode', 'Phone Type')).toBeNull();
  });

  it('limits the priority to 0 to 255', () => {
    render();
    component.form.controls.priority.setValue(300);
    component.form.controls.priority.markAsTouched();
    expect(component.errorOf('priority', 'Priority')).toBe(PRIORITY_MESSAGE);
    component.form.controls.priority.setValue(255);
    expect(component.errorOf('priority', 'Priority')).toBeNull();
    component.form.controls.priority.setValue(null);
    expect(component.errorOf('priority', 'Priority')).toBeNull();
  });

  it('creates the phone for the employee with trimmed values and no carrier by default', () => {
    render();
    component.setType('WRK');
    component.form.patchValue({ number: ' (949) 555-1234 ', extension: ' 12 ', priority: 2 });
    component.save();
    expect(api.create).toHaveBeenCalledWith(7, { typeCode: 'WRK', number: '(949) 555-1234', extension: '12', carrierId: null, priority: 2 });
    expect(close).toHaveBeenCalledWith({ kind: 'saved', phone: PHONE });
  });

  it('edits with the row version and the carrier of the phone', () => {
    render({ mode: 'edit', phone: PHONE });
    expect(component.form.controls.carrier.value).toBe('3');
    component.form.patchValue({ extension: '' });
    component.save();
    expect(api.update).toHaveBeenCalledWith(
      7,
      11,
      jasmine.objectContaining({ typeCode: 'WRK', number: '9495551234', extension: null, carrierId: 3, priority: 2, rowVersion: PHONE.rowVersion }),
    );
    component.setCarrier(NO_CARRIER);
    expect(component.buildPayload().carrierId).toBeNull();
  });

  it('shows the server messages on the fields', () => {
    api.create.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { number: ['Enter a valid phone number.'], typeCode: [DUPLICATE_PHONE_TYPE_MESSAGE] } } })),
    );
    render();
    component.setType('WRK');
    component.form.patchValue({ number: '9495551234' });
    component.save();
    expect(component.errorOf('number', 'Phone#')).toBe('Enter a valid phone number.');
    expect(component.errorOf('typeCode', 'Phone Type')).toBe(DUPLICATE_PHONE_TYPE_MESSAGE);
    expect(component.formError()).toBe('Check the highlighted fields.');
    expect(close).not.toHaveBeenCalled();
  });

  it('shows a conflict with a reload button', () => {
    api.update.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render({ mode: 'edit', phone: PHONE });
    component.save();
    expect(component.conflict()).toBeTrue();
    component.reload();
    expect(close).toHaveBeenCalledWith({ kind: 'reload' });
  });

  it('is read-only in view mode', () => {
    render({ mode: 'view', phone: PHONE });
    expect(component.form.disabled).toBeTrue();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="phone-save"]')).toBeNull();
    component.save();
    expect(api.update).not.toHaveBeenCalled();
  });
});
