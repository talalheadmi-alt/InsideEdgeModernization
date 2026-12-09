import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { ClientReceivingFormDialogComponent } from './client-receiving-form-dialog.component';
import { ClientReceivingApiService } from './client-receiving-api.service';
import { ClientReceivingReportDto } from './client-receiving.models';

const RECORD: ClientReceivingReportDto = {
  recordId: 4,
  clientId: 19,
  subclientId: '1,9',
  contractCd: 'ATTS001',
  toEmail: 'ops@acuative.com',
  rptFreq: 'W',
  rptFormat: 'PDF',
  includeRma: 1,
  reportType: 1,
  excelFriendly: 1,
  activeInd: 'N',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'rv',
};

describe('ClientReceivingFormDialogComponent', () => {
  let fixture: ComponentFixture<ClientReceivingFormDialogComponent>;
  let component: ClientReceivingFormDialogComponent;
  let api: jasmine.SpyObj<ClientReceivingApiService>;

  function render(mode: 'create' | 'edit' | 'view'): void {
    TestBed.configureTestingModule({
      imports: [ClientReceivingFormDialogComponent],
      providers: [
        { provide: ClientReceivingApiService, useValue: api },
        { provide: DialogRef, useValue: { close: jasmine.createSpy('close') } },
        { provide: DIALOG_DATA, useValue: { mode, recordId: mode === 'create' ? undefined : 4 } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(ClientReceivingFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<ClientReceivingApiService>('ClientReceivingApiService', [
      'get', 'create', 'update', 'options', 'clients', 'contracts', 'subclients', 'serialAttributes', 'reportTypes', 'frequencies', 'formats',
    ]);
    api.get.and.returnValue(of(RECORD));
    api.create.and.returnValue(of(RECORD));
    api.update.and.returnValue(of(RECORD));
    api.options.and.returnValue(of({ allowMultipleContracts: false }));
    api.clients.and.returnValue(of([{ clientId: 19, clientName: 'AT&T', activeInd: 'Y' }]));
    api.contracts.and.returnValue(of([{ clientId: 19, contractCd: 'ATTS001', contractName: 'ONE', endDt: '2030-01-01T00:00:00' }]));
    api.subclients.and.returnValue(of([{ subclientId: 1, subclientName: 'EAST' }, { subclientId: 2, subclientName: 'WEST' }]));
    api.serialAttributes.and.returnValue(of([]));
    api.reportTypes.and.returnValue(of([{ value: 1, label: 'Summary' }]));
    api.frequencies.and.returnValue(of([{ value: 'W', label: 'Weekly' }]));
    api.formats.and.returnValue(of([{ value: 'PDF', label: 'PDF' }]));
  });

  it('defaults Include RMA to checked on a new report', () => {
    render('create');
    expect(component.form.controls.includeRma.value).toBe('Y');
    expect(component.form.controls.activeInd.value).toBe('Y');
  });

  it('keeps sub-clients that are no longer active and sends them with the update', () => {
    render('edit');
    expect(component.otherSubclients()).toEqual(['9']);
    component.toggleSubclient('2', true);
    component.save();
    expect(api.update).toHaveBeenCalledWith(4, jasmine.objectContaining({ subclientId: '1,9,2', includeRma: 1, excelFriendly: 1, activeInd: 'N', rowVersion: 'rv' }));
  });

  it('clears sub-clients and contracts when the client changes', () => {
    render('edit');
    component.setClient('20');
    expect(component.pickedSubclients()).toEqual([]);
    expect(component.pickedContracts()).toEqual([]);
    expect(api.subclients).toHaveBeenCalledWith(20);
  });

  it('is read-only with View', () => {
    render('view');
    expect(component.form.disabled).toBeTrue();
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="report-save"]')).toBeNull();
  });
});
