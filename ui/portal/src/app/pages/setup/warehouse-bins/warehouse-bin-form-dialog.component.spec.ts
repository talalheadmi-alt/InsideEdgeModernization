import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { BIN_DISCARD_MESSAGE, WarehouseBinFormDialogComponent, WarehouseBinFormDialogData } from './warehouse-bin-form-dialog.component';
import { WarehouseBinsApiService } from './warehouse-bins-api.service';
import { WhseBinDto } from './warehouse-bins.models';

const RECORD: WhseBinDto = {
  whseId: 4,
  rack: 'A',
  upright: 2,
  shelf: 'C',
  comments: 'Top shelf',
  activeInd: 'Y',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'AAAAAAAAB9E=',
  lastUpdateUserName: 'Admin, Sys',
};

describe('WarehouseBinFormDialogComponent', () => {
  let fixture: ComponentFixture<WarehouseBinFormDialogComponent>;
  let component: WarehouseBinFormDialogComponent;
  let api: jasmine.SpyObj<WarehouseBinsApiService>;
  let close: jasmine.Spy;
  let confirm: jasmine.Spy;
  let success: jasmine.Spy;

  function render(data: WarehouseBinFormDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [WarehouseBinFormDialogComponent],
      providers: [
        { provide: WarehouseBinsApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm } },
      ],
    });
    success = spyOn(TestBed.inject(ToastService), 'success').and.returnValue(1);
    fixture = TestBed.createComponent(WarehouseBinFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    close = jasmine.createSpy('close');
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    api = jasmine.createSpyObj<WarehouseBinsApiService>('WarehouseBinsApiService', ['get', 'create', 'update', 'warehouses', 'racks', 'uprights', 'binLocations']);
    api.warehouses.and.returnValue(of([{ whseId: 4, whseDesc: 'MAIN' }]));
    api.racks.and.returnValue(of(['A', 'B']));
    api.uprights.and.returnValue(of([0, 1, 2]));
    api.binLocations.and.returnValue(of([{ rack: 'A', upright: 1, shelf: 'A' }, { rack: 'A', upright: 1, shelf: 'B' }]));
    api.get.and.returnValue(of(RECORD));
    api.create.and.callFake((body) => of({ ...RECORD, ...body }));
    api.update.and.callFake((_key, body) => of({ ...RECORD, ...body }));
  });

  it('opens a new bin with Active on and the lookups loaded', () => {
    render({ mode: 'create' });
    expect(component.form.getRawValue().activeInd).toBe('Y');
    expect(component.warehouseOptions()).toEqual([{ value: '4', label: '4 - MAIN' }]);
    expect(component.uprightOptions().map((o) => o.value)).toEqual(['0', '1', '2']);
    expect(component.shelfOptions()).toEqual([]);
  });

  it('loads the shelves of the chosen rack and upright', () => {
    render({ mode: 'create' });
    component.setKey('rack', 'A');
    expect(api.binLocations).not.toHaveBeenCalled();
    component.setKey('upright', '1');
    expect(api.binLocations).toHaveBeenCalledWith('A', 1);
    expect(component.shelfOptions().map((o) => o.value)).toEqual(['A', 'B']);
  });

  it('requires the key fields', () => {
    render({ mode: 'create' });
    component.save();
    expect(component.errorOf('whseId', 'Warehouse Id')).toBe('Warehouse Id is required.');
    expect(component.errorOf('shelf', 'Shelf')).toBe('Shelf is required.');
    expect(api.create).not.toHaveBeenCalled();
  });

  it('creates a bin', () => {
    render({ mode: 'create' });
    component.setKey('whseId', '4');
    component.setKey('rack', 'A');
    component.setKey('upright', '1');
    component.setKey('shelf', 'B');
    component.form.controls.comments.setValue('  Mixed Case  ');
    component.save();
    expect(api.create).toHaveBeenCalledWith({ whseId: 4, rack: 'A', upright: 1, shelf: 'B', comments: 'Mixed Case', activeInd: 'Y' });
    expect(success).toHaveBeenCalledWith('Record saved successfully.');
    expect(close).toHaveBeenCalledWith(jasmine.objectContaining({ kind: 'saved' }));
  });

  it('locks the key on edit and sends only comments, active flag and row version', () => {
    const element = render({ mode: 'edit', key: { whseId: 4, rack: 'A', upright: 2, shelf: 'C' } });
    expect(api.get).toHaveBeenCalledWith({ whseId: 4, rack: 'A', upright: 2, shelf: 'C' });
    for (const name of ['whseId', 'rack', 'upright', 'shelf'] as const) expect(component.form.controls[name].disabled).withContext(name).toBeTrue();
    expect(element.querySelector('[data-testid="bin-updated-by"]')!.textContent).toContain('Admin, Sys');
    expect(element.querySelector('[data-testid="bin-updated-at"]')!.textContent).toContain('12/25/2024 02:05 PM');

    component.form.controls.activeInd.setValue('N');
    component.save();
    expect(api.update).toHaveBeenCalledWith(RECORD, { comments: 'Top shelf', activeInd: 'N', rowVersion: 'AAAAAAAAB9E=' });
    expect(success).toHaveBeenCalledWith('Record updated successfully.');
  });

  it('opens read-only without the Update permission', () => {
    const element = render({ mode: 'view', key: { whseId: 4, rack: 'A', upright: 2, shelf: 'C' } });
    expect(component.form.disabled).toBeTrue();
    expect(element.querySelector('[data-testid="bin-save"]')).toBeNull();
  });

  it('puts the server errors under the warehouse and rack', () => {
    api.create.and.returnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { code: 'validation.failed', errors: { whseId: ['Warehouse is not valid.'], rack: ['Not a bin location.'] } },
          }),
      ),
    );
    render({ mode: 'create' });
    component.setKey('whseId', '4');
    component.setKey('rack', 'A');
    component.setKey('upright', '1');
    component.setKey('shelf', 'B');
    component.save();
    expect(component.errorOf('whseId', 'Warehouse Id')).toBe('Warehouse is not valid.');
    expect(component.errorOf('rack', 'Rack')).toBe('Not a bin location.');
  });

  it('offers a reload after a concurrency conflict', () => {
    api.update.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    const element = render({ mode: 'edit', key: { whseId: 4, rack: 'A', upright: 2, shelf: 'C' } });
    component.save();
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="bin-conflict"]')).not.toBeNull();
    element.querySelector<HTMLButtonElement>('[data-testid="bin-reload"]')!.click();
    expect(api.get).toHaveBeenCalledTimes(2);
  });

  it('asks before discarding unsaved changes', () => {
    confirm.and.returnValue(of(true));
    render({ mode: 'create' });
    component.setKey('rack', 'A');
    component.requestClose();
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: BIN_DISCARD_MESSAGE }));
    expect(close).toHaveBeenCalled();
  });
});
