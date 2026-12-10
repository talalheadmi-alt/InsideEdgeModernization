import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject, of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { latestYear } from './truck-form.rules';
import { TruckFormDialogComponent, TruckFormDialogData, reassignMessage } from './truck-form-dialog.component';
import { TruckHistoryDialogComponent } from './truck-history-dialog.component';
import { TruckMaintenanceDialogComponent } from './truck-maintenance-dialog.component';
import { TrucksApiService } from './trucks-api.service';
import { TruckDto, TruckEmployeeOption } from './trucks.models';

const RECORD: TruckDto = {
  truckId: 5,
  assignedTruckNumber: 645,
  vin: '1GTW7AFP9P1137667',
  year: 2023,
  make: 'GMC',
  model: 'SAVANA 2500',
  mileage: 100,
  acIndicator: 'Y',
  activeIndicator: 'Y',
  gpsEnabled: true,
  assignedEmployeeId: 700,
  assignedEmployeeLastName: 'SMITH',
  assignedEmployeeFirstName: 'ANN',
  assignedEmployeeActiveIndicator: 'Y',
  lastUpdateUserId: 1,
  lastUpdateDate: '2024-12-25T14:05:00',
  lastUpdateUserName: '1 - Admin, Sys',
  rowVersion: 'AAAAAAAAB9E=',
};

const EMPLOYEES: TruckEmployeeOption[] = [
  { employeeId: 701, lastName: 'JONES', firstName: 'BOB', activeIndicator: 'Y', truckId: 9, assignedTruckNumber: 640 },
  { employeeId: 702, lastName: 'LEE', firstName: 'CY', activeIndicator: 'Y', truckId: null, assignedTruckNumber: null },
];

describe('TruckFormDialogComponent', () => {
  let fixture: ComponentFixture<TruckFormDialogComponent>;
  let component: TruckFormDialogComponent;
  let api: jasmine.SpyObj<TrucksApiService>;
  let close: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let confirm: jasmine.Spy;
  let confirmed: boolean;

  function render(data: TruckFormDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [TruckFormDialogComponent],
      providers: [
        { provide: TrucksApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(TruckFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  function fill(): void {
    component.form.patchValue({ assignedTruckNumber: '760', vin: '1gcwgafp2s1264527', mileage: '10' });
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<TrucksApiService>('TrucksApiService', ['get', 'create', 'update', 'list', 'options', 'employees', 'employee']);
    api.get.and.returnValue(of(RECORD));
    api.create.and.returnValue(of(RECORD));
    api.update.and.returnValue(of(RECORD));
    api.list.and.returnValue(of({ items: [], page: 1, pageSize: 1, totalCount: 0, totalPages: 0 }));
    api.options.and.returnValue(of({ maintenancePermission: 'View' }));
    api.employees.and.returnValue(of(EMPLOYEES));
    api.employee.and.returnValue(of(EMPLOYEES[1]));
    close = jasmine.createSpy('close');
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    confirmed = true;
    confirm = jasmine.createSpy('confirm').and.callFake(() => of(confirmed));
  });

  it('starts a new truck with AC Indicator and Active checked and GPS Enabled unchecked (legacy ClearControls)', () => {
    const element = render({ mode: 'create' });
    expect(component.form.controls.acIndicator.value).toBe('Y');
    expect(component.form.controls.activeIndicator.value).toBe('Y');
    expect(component.form.controls.gpsEnabled.value).toBeFalse();
    expect(component.form.controls.assignedTruckNumber.enabled).toBeTrue();
    expect(element.querySelector('[data-testid="truck-open-maintenance"]')).toBeNull();
    expect(element.querySelector('[data-testid="truck-open-history"]')).toBeNull();
  });

  it('requires Assigned Truck Num, VIN and Mileage', () => {
    render({ mode: 'create' });
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    expect(component.errorOf('assignedTruckNumber', 'Assigned Truck Num')).toBe('Assigned Truck Num is required.');
    expect(component.errorOf('vin', 'VIN')).toBe('VIN is required.');
    expect(component.errorOf('mileage', 'Mileage')).toBe('Mileage is required.');
  });

  it('checks the legacy number, year and date ranges', () => {
    render({ mode: 'create' });
    fill();
    component.form.patchValue({
      assignedTruckNumber: '40000',
      capNumber: '40000',
      mileage: '3000000000',
      year: String(latestYear() + 1),
      registrationExpireDate: '2080-01-01T00:00:00',
    });
    component.form.markAllAsTouched();
    expect(component.errorOf('assignedTruckNumber', 'Assigned Truck Num')).toBe('Enter an assigned truck number from 1 to 32767.');
    expect(component.errorOf('capNumber', 'Cap Num')).toBe('Enter a cap number from 0 to 32767.');
    expect(component.errorOf('mileage', 'Mileage')).toBe('Enter a mileage from 0 to 2147483647.');
    expect(component.errorOf('year', 'Year')).toBe(`Enter a year from 1 to ${latestYear()}.`);
    expect(component.errorOf('registrationExpireDate', 'Reg Exp Date')).toBe('Enter a registration expiry date from 01/01/1900 to 06/06/2079.');
  });

  it('refuses a truck number that exists (legacy txtAssTruckNum_Leave)', () => {
    api.list.and.returnValue(of({ items: [RECORD], page: 1, pageSize: 1, totalCount: 1, totalPages: 1 }));
    render({ mode: 'create' });
    component.form.controls.assignedTruckNumber.setValue('645');
    component.checkTruckNumber();
    expect(api.list).toHaveBeenCalledWith({ page: 1, pageSize: 1, searchBy: 'truckNumber', search: '645' });
    expect(component.errorOf('assignedTruckNumber', 'Assigned Truck Num')).toBe('Truck number 645 already exists.');
  });

  it('upper-cases the text, sends blank and 0 as empty and creates the truck', () => {
    render({ mode: 'create' });
    fill();
    component.form.patchValue({ make: ' chevy ', year: '0', capNumber: '', comments: '  front bumper  ', registrationExpireDate: '2027-03-31T00:00:00' });
    component.form.controls.assignedEmployeeId.setValue(702);
    component.save();
    expect(api.create).toHaveBeenCalledWith(
      jasmine.objectContaining({
        assignedTruckNumber: 760,
        vin: '1GCWGAFP2S1264527',
        make: 'CHEVY',
        year: null,
        capNumber: null,
        mileage: 10,
        comments: 'front bumper',
        registrationExpireDate: '2027-03-31T00:00:00',
        acIndicator: 'Y',
        activeIndicator: 'Y',
        gpsEnabled: false,
        assignedEmployeeId: 702,
      }),
    );
    expect(close).toHaveBeenCalledWith({ kind: 'saved', record: RECORD });
  });

  it('keeps the truck number of a saved truck and updates with the row version', () => {
    api.update.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render({ mode: 'edit', truckId: 5 });
    expect(api.options).toHaveBeenCalled();
    expect(component.form.controls.assignedTruckNumber.disabled).toBeTrue();
    expect(component.form.controls.assignedTruckNumber.value).toBe('645');
    component.form.controls.mileage.setValue('1200');
    component.save();
    expect(api.update).toHaveBeenCalledWith(5, jasmine.objectContaining({ mileage: 1200, assignedEmployeeId: 700, rowVersion: RECORD.rowVersion }));
    expect(component.conflict()).toBeTrue();
  });

  it('shows server field errors under the fields', () => {
    api.update.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { assignedEmployeeId: ['Employee 702 does not exist or is not active.'] } } })),
    );
    render({ mode: 'edit', truckId: 5, maintenancePermission: 'Update' });
    component.save();
    expect(component.errorOf('assignedEmployeeId', 'Assigned To')).toBe('Employee 702 does not exist or is not active.');
  });

  it('asks before taking an employee from another truck and keeps the previous one when declined (legacy message 20003)', () => {
    render({ mode: 'edit', truckId: 5, maintenancePermission: 'Update' });
    component.employeeSource.search('').subscribe();
    confirmed = false;
    component.form.controls.assignedEmployeeId.setValue(701);
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: reassignMessage(EMPLOYEES[0]) }));
    expect(component.form.controls.assignedEmployeeId.value).toBe(700);

    confirmed = true;
    component.form.controls.assignedEmployeeId.setValue(701);
    expect(component.form.controls.assignedEmployeeId.value).toBe(701);
    confirm.calls.reset();
    component.form.controls.assignedEmployeeId.setValue(702);
    expect(confirm).not.toHaveBeenCalled();
    expect(reassignMessage(EMPLOYEES[0])).toContain('JONES, BOB is already assigned to truck 640');
  });

  it('unassigns the employee with Unassign Employee', () => {
    render({ mode: 'edit', truckId: 5, maintenancePermission: 'Update' });
    component.setUnassign(true);
    expect(component.form.controls.assignedEmployeeId.disabled).toBeTrue();
    expect(component.employeeIdText()).toBe('');
    component.save();
    expect(api.update).toHaveBeenCalledWith(5, jasmine.objectContaining({ assignedEmployeeId: null }));
  });

  it('opens Truck Maintenance and History for a saved truck', () => {
    const element = render({ mode: 'edit', truckId: 5, maintenancePermission: 'Update' });
    fixture.detectChanges();
    (element.querySelector('[data-testid="truck-open-maintenance"]') as HTMLButtonElement).click();
    (element.querySelector('[data-testid="truck-open-history"]') as HTMLButtonElement).click();
    expect(openDialog.calls.argsFor(0)[0]).toBe(TruckMaintenanceDialogComponent);
    expect(openDialog.calls.argsFor(0)[1].data).toEqual({ truckId: 5, truckNumber: 645, permission: 'Update' });
    expect(openDialog.calls.argsFor(1)[0]).toBe(TruckHistoryDialogComponent);
  });

  it('hides Truck Maintenance without the sub-form permission', () => {
    const element = render({ mode: 'edit', truckId: 5, maintenancePermission: 'None' });
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="truck-open-maintenance"]')).toBeNull();
    expect(element.querySelector('[data-testid="truck-open-history"]')).not.toBeNull();
  });

  it('is read-only without Update', () => {
    const element = render({ mode: 'view', truckId: 5, maintenancePermission: 'View' });
    fixture.detectChanges();
    expect(component.form.disabled).toBeTrue();
    expect(element.querySelector('[data-testid="truck-save"]')).toBeNull();
    expect(element.textContent).toContain('1 - Admin, Sys');
    expect(element.querySelector('[data-testid="truck-employee-id"]')!.textContent!.trim()).toBe('700');
    const vin = element.querySelector('#truck-vin') as HTMLInputElement;
    expect(vin.readOnly || vin.disabled).toBeTrue();
    const comments = element.querySelector('#truck-comments') as HTMLTextAreaElement;
    expect(comments.readOnly || comments.disabled).toBeTrue();
  });

  it('keeps the truck number of a saved truck read-only on the screen', () => {
    const element = render({ mode: 'edit', truckId: 5, maintenancePermission: 'Update' });
    fixture.detectChanges();
    const number = element.querySelector('[data-testid="truck-number"]') as HTMLInputElement;
    expect(number.readOnly || number.disabled).toBeTrue();
    const vin = element.querySelector('#truck-vin') as HTMLInputElement;
    expect(vin.readOnly).toBeFalse();
  });
});
