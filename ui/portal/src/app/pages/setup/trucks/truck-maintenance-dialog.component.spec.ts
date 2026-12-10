import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject, of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { TruckMaintenanceDialogComponent, TruckMaintenanceDialogData, formatAmount } from './truck-maintenance-dialog.component';
import { TruckMaintenanceRecordDialogComponent } from './truck-maintenance-record-dialog.component';
import { TrucksApiService } from './trucks-api.service';
import { TruckMaintenanceDto } from './trucks.models';

const ROW: TruckMaintenanceDto = {
  truckId: 5,
  maintenanceDate: '2026-12-01T15:30:00.997',
  mileage: 178539,
  servicedBy: 'PEPBOYS',
  maintenanceAmount: 1080.54,
  purchaseOrderNumber: 'PO-1',
  comments: 'REPLACE BATTERY',
  driverEmployeeId: 700,
  driverName: 'SMITH, ANN',
  approvedByEmployeeId: 9,
  approvedByName: '9',
  lastUpdateUserId: 1,
  lastUpdateDate: '2026-12-01T15:30:00',
  lastUpdateUserName: '1 - Admin, Sys',
  rowVersion: 'AAAA',
};

describe('TruckMaintenanceDialogComponent', () => {
  let fixture: ComponentFixture<TruckMaintenanceDialogComponent>;
  let component: TruckMaintenanceDialogComponent;
  let api: jasmine.SpyObj<TrucksApiService>;
  let openDialog: jasmine.Spy;
  let confirmed: boolean;

  function render(data: TruckMaintenanceDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [TruckMaintenanceDialogComponent],
      providers: [
        { provide: TrucksApiService, useValue: api },
        { provide: DialogRef, useValue: { close: jasmine.createSpy('close') } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(confirmed) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(TruckMaintenanceDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    confirmed = true;
    api = jasmine.createSpyObj<TrucksApiService>('TrucksApiService', ['maintenance', 'deleteMaintenance']);
    api.maintenance.and.returnValue(of([ROW]));
    api.deleteMaintenance.and.returnValue(of(undefined));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
  });

  it('lists the records with the legacy captions, dates and currency', () => {
    const element = render({ truckId: 5, truckNumber: 645, permission: 'Update' });
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(['Maint Date', 'Mileage', 'Serviced By', 'Maint Amt', 'PO Number', 'Driver', 'Approved By', 'Comments', 'Actions']);
    expect(element.textContent).toContain('12/01/2026');
    expect(element.textContent).toContain('$1,080.54');
    expect(element.textContent).toContain('SMITH, ANN');
    expect(component.title).toBe('Truck Maintenance of Truck 645');
    expect(formatAmount(0)).toBe('$0.00');
  });

  it('adds and edits records with Update', () => {
    const element = render({ truckId: 5, truckNumber: 645, permission: 'Update' });
    (element.querySelector('[data-testid="truck-maintenance-add"]') as HTMLButtonElement).click();
    component.open(ROW);
    expect(openDialog.calls.argsFor(0)[0]).toBe(TruckMaintenanceRecordDialogComponent);
    expect(openDialog.calls.argsFor(0)[1].data).toEqual({ truckId: 5, mode: 'create', record: undefined });
    expect(openDialog.calls.argsFor(1)[1].data).toEqual({ truckId: 5, mode: 'edit', record: ROW });
  });

  it('deletes a record after the confirmation with its row version (legacy btnDel_Click)', () => {
    render({ truckId: 5, truckNumber: 645, permission: 'Update' });
    component.remove(ROW);
    expect(api.deleteMaintenance).toHaveBeenCalledWith(5, ROW.maintenanceDate, 'AAAA');
    expect(api.maintenance).toHaveBeenCalledTimes(2);
    confirmed = false;
    api.deleteMaintenance.calls.reset();
    component.remove(ROW);
    expect(api.deleteMaintenance).not.toHaveBeenCalled();
  });

  it('reloads when another user changed the record', () => {
    api.deleteMaintenance.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render({ truckId: 5, truckNumber: 645, permission: 'Update' });
    component.remove(ROW);
    expect(component.error()).toBe('The record was changed or deleted by another user. The list was reloaded.');
    expect(api.maintenance).toHaveBeenCalledTimes(2);
  });

  it('opens the records read-only with the View permission', () => {
    const element = render({ truckId: 5, truckNumber: null, permission: 'View' });
    expect(element.querySelector('[data-testid="truck-maintenance-add"]')).toBeNull();
    expect(element.querySelector('[data-testid="truck-maintenance-delete"]')).toBeNull();
    component.open(ROW);
    expect(openDialog.calls.mostRecent().args[1].data.mode).toBe('view');
    expect(component.title).toBe('Truck Maintenance');
  });
});
