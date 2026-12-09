import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { VendorEmployeesDialogComponent, VendorEmployeesDialogData, employeeLabel } from './vendor-employees-dialog.component';
import { VendorsApiService } from './vendors-api.service';
import { VendorEmployeeDto } from './vendors.models';

const ASSIGNED: VendorEmployeeDto = {
  vndrId: 5,
  empId: 700,
  empLastName: 'SMITH',
  empFirstName: 'ANN',
  empTypeCd: 'TECH',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  lastUpdateUserName: '1 - Admin, Sys',
  rowVersion: 'AAAAAAAAB9E=',
};

describe('VendorEmployeesDialogComponent', () => {
  let fixture: ComponentFixture<VendorEmployeesDialogComponent>;
  let component: VendorEmployeesDialogComponent;
  let api: jasmine.SpyObj<VendorsApiService>;
  let confirmed: boolean;

  function render(data: VendorEmployeesDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [VendorEmployeesDialogComponent],
      providers: [
        { provide: VendorsApiService, useValue: api },
        { provide: DialogRef, useValue: { close: jasmine.createSpy('close') } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(confirmed) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(VendorEmployeesDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    confirmed = true;
    api = jasmine.createSpyObj<VendorsApiService>('VendorsApiService', ['employees', 'employeeCandidates', 'addEmployee', 'removeEmployee']);
    api.employees.and.returnValue(of([ASSIGNED]));
    api.employeeCandidates.and.returnValue(
      of([
        { empId: 700, empLastName: 'SMITH', empFirstName: 'ANN', empTypeCd: 'TECH', vndrId: 5 },
        { empId: 701, empLastName: 'JONES', empFirstName: 'BOB', empTypeCd: 'TS', vndrId: 9 },
        { empId: 702, empLastName: 'LEE', empFirstName: 'CY', empTypeCd: 'TECH', vndrId: null },
      ]),
    );
    api.addEmployee.and.returnValue(of(ASSIGNED));
    api.removeEmployee.and.returnValue(of(undefined));
  });

  it('lists the employees and offers only the ones without a vendor', () => {
    const element = render({ vndrId: 5, vndrName: 'ACME', permission: 'Update' });
    expect(element.textContent).toContain('SMITH');
    expect(component.candidateOptions()).toEqual([{ value: '702', label: '702 - LEE, CY (TECH)' }]);
  });

  it('assigns the selected employee and reloads', () => {
    render({ vndrId: 5, vndrName: 'ACME', permission: 'Update' });
    component.select('702');
    component.add();
    expect(api.addEmployee).toHaveBeenCalledWith(5, 702);
    expect(api.employees).toHaveBeenCalledTimes(2);
  });

  it('shows the server rule as the error', () => {
    api.addEmployee.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { empId: ['Employee 702 is already assigned to vendor 9.'] } } })),
    );
    render({ vndrId: 5, vndrName: 'ACME', permission: 'Update' });
    component.select('702');
    component.add();
    expect(component.error()).toBe('Employee 702 is already assigned to vendor 9.');
  });

  it('removes an employee after the confirmation, with its row version', () => {
    render({ vndrId: 5, vndrName: 'ACME', permission: 'Update' });
    component.remove(ASSIGNED);
    expect(api.removeEmployee).toHaveBeenCalledWith(5, 700, ASSIGNED.rowVersion);
    confirmed = false;
    api.removeEmployee.calls.reset();
    component.remove(ASSIGNED);
    expect(api.removeEmployee).not.toHaveBeenCalled();
  });

  it('is read-only with the View permission', () => {
    const element = render({ vndrId: 5, vndrName: 'ACME', permission: 'View' });
    expect(api.employeeCandidates).not.toHaveBeenCalled();
    expect(element.querySelector('[data-testid="vendor-employees-add"]')).toBeNull();
    expect(element.querySelector('[data-testid="vendor-employees-remove"]')).toBeNull();
  });

  it('labels an employee with its id, name and type', () => {
    expect(employeeLabel({ empId: 7, empLastName: 'DOE ', empFirstName: 'JANE', empTypeCd: 'TS' })).toBe('7 - DOE, JANE (TS)');
  });
});
