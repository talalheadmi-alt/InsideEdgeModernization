import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject, of } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { EmployeePhone, EmployeePhoneEmployee } from '../employee-phone-numbers/models/employee-phone-numbers.models';
import { EmployeePhoneEditDialogComponent } from './employee-phone-edit-dialog.component';
import { EmployeePhoneNumbersDialogComponent } from './employee-phone-numbers-dialog.component';
import { EmployeesApiService } from './employees-api.service';
import { EmployeeTabDialogData } from './employees.models';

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

describe('EmployeePhoneNumbersDialogComponent', () => {
  let fixture: ComponentFixture<EmployeePhoneNumbersDialogComponent>;
  let component: EmployeePhoneNumbersDialogComponent;
  let api: jasmine.SpyObj<EmployeesApiService>;
  let openDialog: jasmine.Spy;

  function render(data: Partial<EmployeeTabDialogData> = {}): HTMLElement {
    TestBed.configureTestingModule({
      imports: [EmployeePhoneNumbersDialogComponent],
      providers: [
        { provide: EmployeesApiService, useValue: api },
        { provide: DialogRef, useValue: { close: jasmine.createSpy('close') } },
        { provide: DIALOG_DATA, useValue: { employeeId: 7, name: '7 - DOE, JOHN', canUpdate: true, ...data } },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(EmployeePhoneNumbersDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<EmployeesApiService>('EmployeesApiService', ['phones', 'phoneTypes', 'carriers', 'deletePhone']);
    api.phones.and.returnValue(of({ employee: EMPLOYEE, phones: [PHONE] }));
    api.phoneTypes.and.returnValue(
      of([
        { code: 'WRK', description: 'Work' },
        { code: 'CEL', description: 'Cell' },
      ]),
    );
    api.carriers.and.returnValue(of([{ carrierId: 3, carrierName: 'VERIZON' }]));
    api.deletePhone.and.returnValue(of(undefined));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
  });

  it('lists the phone numbers in the phone mask of the country with the legacy captions', () => {
    const element = render();
    expect(api.phones).toHaveBeenCalledWith(7);
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers.slice(0, 5)).toEqual(['Phone Number', 'Extension', 'Type', 'Carrier', 'Priority']);
    expect(element.textContent).toContain('(949) 555-1234');
    expect(element.textContent).toContain('VERIZON');
  });

  it('opens the phone popup with the other phone types of the employee', () => {
    render();
    component.add();
    expect(openDialog.calls.mostRecent().args[0]).toBe(EmployeePhoneEditDialogComponent);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual(
      jasmine.objectContaining({ mode: 'create', employee: EMPLOYEE, otherTypeCodes: ['WRK'], carriers: [{ carrierId: 3, carrierName: 'VERIZON' }] }),
    );
    component.onAction('open', PHONE);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual(jasmine.objectContaining({ mode: 'edit', phone: PHONE, otherTypeCodes: [] }));
  });

  it('deletes a phone number after the legacy confirmation and reloads', () => {
    render();
    api.phones.calls.reset();
    component.onAction('delete', PHONE);
    expect(api.deletePhone).toHaveBeenCalledWith(7, 11);
    expect(api.phones).toHaveBeenCalled();
  });

  it('opens the phone numbers read-only without Update', () => {
    const element = render({ canUpdate: false });
    expect(element.querySelector('[data-testid="tab-phones-add"]')).toBeNull();
    expect(component.actions().map((a) => a.id)).toEqual(['open']);
    expect(api.phoneTypes).not.toHaveBeenCalled();
    component.onAction('delete', PHONE);
    expect(api.deletePhone).not.toHaveBeenCalled();
    component.onAction('open', PHONE);
    expect(openDialog.calls.mostRecent().args[1].data.mode).toBe('view');
  });
});
