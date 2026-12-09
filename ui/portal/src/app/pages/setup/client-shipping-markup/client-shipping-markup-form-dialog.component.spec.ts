import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { FormControl } from '@angular/forms';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import {
  ClientShippingMarkupFormDialogComponent,
  ClientShippingMarkupFormDialogData,
  DUPLICATE_MESSAGE,
  markupValidator,
} from './client-shipping-markup-form-dialog.component';
import { ClientShippingMarkupApiService } from './client-shipping-markup-api.service';
import { ClientShippingMarkupDto } from './client-shipping-markup.models';

const RECORD: ClientShippingMarkupDto = {
  clientId: 19,
  contractCd: 'ATTS001',
  shipCd: 'UPS',
  markupPct: 12.5,
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'rv',
  clientName: 'AT&T',
};

describe('ClientShippingMarkupFormDialogComponent', () => {
  let fixture: ComponentFixture<ClientShippingMarkupFormDialogComponent>;
  let component: ClientShippingMarkupFormDialogComponent;
  let api: jasmine.SpyObj<ClientShippingMarkupApiService>;

  function render(data: ClientShippingMarkupFormDialogData): void {
    TestBed.configureTestingModule({
      imports: [ClientShippingMarkupFormDialogComponent],
      providers: [
        { provide: ClientShippingMarkupApiService, useValue: api },
        { provide: DialogRef, useValue: { close: jasmine.createSpy('close') } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(ClientShippingMarkupFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<ClientShippingMarkupApiService>('ClientShippingMarkupApiService', ['get', 'create', 'update', 'clients', 'contracts', 'shipMethods']);
    api.get.and.returnValue(of(RECORD));
    api.create.and.returnValue(of(RECORD));
    api.update.and.returnValue(of(RECORD));
    api.clients.and.returnValue(of([{ clientId: 19, clientName: 'AT&T' }]));
    api.contracts.and.returnValue(of([{ clientId: 19, clientName: 'AT&T', contractCd: 'ATTS001', contractName: 'ONE' }]));
    api.shipMethods.and.returnValue(of([{ shipCd: 'UPS', shipDesc: 'UPS GROUND', carrierCd: 'UPS', activeInd: 'Y' }]));
  });

  it('checks the decimal(5,2) markup', () => {
    expect(markupValidator(new FormControl('999.99'))).toBeNull();
    expect(markupValidator(new FormControl('1000'))).toEqual({ markup: true });
    expect(markupValidator(new FormControl('1.234'))).toEqual({ markup: true });
  });

  it('creates with an optional contract (empty means every contract)', () => {
    render({ mode: 'create' });
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    component.setClient('19');
    expect(api.contracts).toHaveBeenCalledWith(19);
    component.setShip('UPS');
    component.form.controls.markupPct.setValue('12.5');
    component.save();
    expect(api.create).toHaveBeenCalledWith({ clientId: 19, contractCd: null, shipCd: 'UPS', markupPct: 12.5 });
  });

  it('shows the legacy duplicate message', () => {
    api.create.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.duplicate' } })));
    render({ mode: 'create' });
    component.setClient('19');
    component.setShip('UPS');
    component.form.controls.markupPct.setValue('1');
    component.save();
    expect(component.formError()).toBe(DUPLICATE_MESSAGE);
  });

  it('keeps the key read-only and updates only the markup with the row version', () => {
    render({ mode: 'edit', key: { clientId: 19, contractCd: 'ATTS001', shipCd: 'UPS' } });
    expect(component.form.controls.clientId.disabled).toBeTrue();
    expect(component.form.controls.shipCd.disabled).toBeTrue();
    component.form.controls.markupPct.setValue('3');
    component.save();
    expect(api.update).toHaveBeenCalledWith({ clientId: 19, contractCd: 'ATTS001', shipCd: 'UPS' }, { markupPct: 3, rowVersion: 'rv' });
  });
});
