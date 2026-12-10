import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { isoDay } from './truck-form.rules';
import { TruckMaintenanceRecordDialogComponent, TruckMaintenanceRecordDialogData } from './truck-maintenance-record-dialog.component';
import { TrucksApiService } from './trucks-api.service';
import { TruckMaintenanceDto } from './trucks.models';

const RECORD: TruckMaintenanceDto = {
  truckId: 5,
  maintenanceDate: '2026-11-02T09:00:00.997',
  mileage: 178539,
  servicedBy: 'PEPBOYS',
  maintenanceAmount: 80.5,
  purchaseOrderNumber: 'PO-1',
  comments: 'REPLACE BATTERY',
  driverEmployeeId: 700,
  driverName: 'SMITH, ANN',
  approvedByEmployeeId: null,
  approvedByName: null,
  lastUpdateUserId: 1,
  lastUpdateDate: '2026-11-02T09:00:00',
  lastUpdateUserName: '1 - Admin, Sys',
  rowVersion: 'AAAA',
};

describe('TruckMaintenanceRecordDialogComponent', () => {
  let fixture: ComponentFixture<TruckMaintenanceRecordDialogComponent>;
  let component: TruckMaintenanceRecordDialogComponent;
  let api: jasmine.SpyObj<TrucksApiService>;
  let close: jasmine.Spy;

  function render(data: TruckMaintenanceRecordDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [TruckMaintenanceRecordDialogComponent],
      providers: [
        { provide: TrucksApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(TruckMaintenanceRecordDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<TrucksApiService>('TrucksApiService', ['createMaintenance', 'updateMaintenance', 'employees', 'employee']);
    api.createMaintenance.and.returnValue(of(RECORD));
    api.updateMaintenance.and.returnValue(of(RECORD));
    api.employees.and.returnValue(of([]));
    api.employee.and.returnValue(of({ employeeId: 700, lastName: 'SMITH', firstName: 'ANN', activeIndicator: 'Y' }));
    close = jasmine.createSpy('close');
  });

  it('starts a new record with today (legacy btnNew_Click)', () => {
    render({ truckId: 5, mode: 'create' });
    expect(component.form.controls.maintenanceDate.value).toBe(`${isoDay(new Date())}T00:00:00`);
  });

  it('requires the date and refuses a date later than today (legacy message 551)', () => {
    render({ truckId: 5, mode: 'create' });
    component.form.controls.maintenanceDate.setValue(null);
    component.save();
    expect(component.errorOf('maintenanceDate', 'Maint Date')).toBe('Maint Date is required.');
    const tomorrow = new Date();
    tomorrow.setDate(tomorrow.getDate() + 1);
    component.form.controls.maintenanceDate.setValue(`${isoDay(tomorrow)}T00:00:00`);
    component.save();
    expect(component.errorOf('maintenanceDate', 'Maint Date')).toBe('The maintenance date cannot be later than today.');
    expect(api.createMaintenance).not.toHaveBeenCalled();
  });

  it('checks the mileage range and the currency cell', () => {
    render({ truckId: 5, mode: 'create' });
    component.form.patchValue({ mileage: '3000000000', maintenanceAmount: '12.345' });
    component.form.markAllAsTouched();
    expect(component.errorOf('mileage', 'Mileage')).toBe('Enter a mileage from 0 to 2147483647.');
    expect(component.errorOf('maintenanceAmount', 'Maint Amt')).toBe('Enter a maintenance amount from 0.00 to 999999.99.');
    component.form.patchValue({ maintenanceAmount: '1000000' });
    expect(component.errorOf('maintenanceAmount', 'Maint Amt')).toBe('Enter a maintenance amount from 0.00 to 999999.99.');
  });

  it('upper-cases Serviced By and PO Number, saves an empty amount as 0.00 and creates the record', () => {
    render({ truckId: 5, mode: 'create' });
    component.form.patchValue({ servicedBy: ' pep boys ', purchaseOrderNumber: 'po-1', comments: '  oil  ', driverEmployeeId: 700 });
    component.save();
    expect(api.createMaintenance).toHaveBeenCalledWith(
      5,
      jasmine.objectContaining({
        servicedBy: 'PEP BOYS',
        purchaseOrderNumber: 'PO-1',
        maintenanceAmount: 0,
        mileage: null,
        comments: 'oil',
        driverEmployeeId: 700,
        approvedByEmployeeId: null,
        rowVersion: null,
      }),
    );
    expect(close).toHaveBeenCalledWith({ kind: 'saved', record: RECORD });
  });

  it('updates a record by its date key with the row version and reports a conflict', () => {
    api.updateMaintenance.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render({ truckId: 5, mode: 'edit', record: RECORD });
    expect(component.form.controls.maintenanceAmount.value).toBe('80.50');
    component.form.controls.mileage.setValue('178600');
    component.save();
    expect(api.updateMaintenance).toHaveBeenCalledWith(5, RECORD.maintenanceDate, jasmine.objectContaining({ mileage: 178600, rowVersion: 'AAAA' }));
    expect(component.conflict()).toBeTrue();
  });

  it('is read-only with the View permission', () => {
    const element = render({ truckId: 5, mode: 'view', record: RECORD });
    expect(component.form.disabled).toBeTrue();
    expect(element.querySelector('[data-testid="maintenance-record-save"]')).toBeNull();
    expect((element.querySelector('#maintenance-date') as HTMLInputElement).value).toBe('11/02/2026');
    const mileage = element.querySelector('#maintenance-mileage') as HTMLInputElement;
    expect(mileage.readOnly || mileage.disabled).toBeTrue();
  });
});
