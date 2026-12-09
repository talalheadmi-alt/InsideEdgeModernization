import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { invalidEmail, joinList, splitList, toggleItem } from '../automated-report.shared';
import { ClientInventoryFormDialogComponent, ClientInventoryFormDialogData } from './client-inventory-form-dialog.component';
import { ClientInventoryApiService } from './client-inventory-api.service';
import { ClientInventoryReportDto } from './client-inventory.models';

const RECORD: ClientInventoryReportDto = {
  recordId: 3,
  clientId: 19,
  contractCd: 'ATTS001',
  toEmail: 'ops@acuative.com',
  rptFreq: 'D',
  rptFormat: 'XLS            ',
  includeSubWhse: 1,
  reportType: 2,
  includeField: 1,
  includeVendor: 0,
  includeClientPo: 0,
  onlyShortages: 3,
  appAttributes: '1-3',
  excelFriendly: 0,
  activeInd: 'Y',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'rv',
};

describe('automated report helpers', () => {
  it('checks every address with the legacy e-mail rule', () => {
    expect(invalidEmail('a@acuative.com; b@x.org')).toBeNull();
    expect(invalidEmail('a@acuative.com;bad')).toBe('bad');
    expect(invalidEmail('')).toBeNull();
  });

  it('splits and joins the comma lists and caps a picked list', () => {
    expect(splitList(' A, B,,A ')).toEqual(['A', 'B']);
    expect(joinList([])).toBeNull();
    expect(joinList(['A', 'B'])).toBe('A,B');
    expect(toggleItem(['1', '2', '3'], '4', true, 3)).toEqual(['1', '2', '3']);
    expect(toggleItem(['1', '2'], '1', false)).toEqual(['2']);
  });
});

describe('ClientInventoryFormDialogComponent', () => {
  let fixture: ComponentFixture<ClientInventoryFormDialogComponent>;
  let component: ClientInventoryFormDialogComponent;
  let api: jasmine.SpyObj<ClientInventoryApiService>;
  let close: jasmine.Spy;

  function render(data: ClientInventoryFormDialogData, allowMultipleContracts = false): void {
    api.options.and.returnValue(of({ allowMultipleContracts }));
    TestBed.configureTestingModule({
      imports: [ClientInventoryFormDialogComponent],
      providers: [
        { provide: ClientInventoryApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(ClientInventoryFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<ClientInventoryApiService>('ClientInventoryApiService', [
      'get', 'create', 'update', 'options', 'clients', 'contracts', 'serialAttributes', 'reportTypes', 'shortageTypes', 'frequencies', 'formats',
    ]);
    api.get.and.returnValue(of(RECORD));
    api.create.and.returnValue(of(RECORD));
    api.update.and.returnValue(of(RECORD));
    api.clients.and.returnValue(of([{ clientId: 19, clientName: 'AT&T', activeInd: 'Y' }]));
    api.contracts.and.returnValue(of([
      { clientId: 19, contractCd: 'ATTS001', contractName: 'ONE', endDt: '2030-01-01T00:00:00' },
      { clientId: 19, contractCd: 'ATTS002', contractName: 'TWO', endDt: '2030-01-01T00:00:00' },
    ]));
    api.serialAttributes.and.returnValue(of([{ id: '1-3', label: 'SEC - Data PAK ID' }]));
    api.reportTypes.and.returnValue(of([{ value: 0, label: 'Summary & Details' }]));
    api.shortageTypes.and.returnValue(of([{ value: 0, label: 'No' }]));
    api.frequencies.and.returnValue(of([{ value: 'D', label: 'Daily(Tuesday - Saturday)' }]));
    api.formats.and.returnValue(of([{ value: 'XLS', label: 'XLS' }]));
    close = jasmine.createSpy('close');
  });

  it('requires one contract without the AllowMultipleContracts permission', () => {
    render({ mode: 'create' });
    component.setClient('19');
    component.form.patchValue({ toEmail: 'ops@acuative.com', rptFreq: 'D', rptFormat: 'XLS' });
    component.save();
    expect(component.contractError()).toBe('Contract Cd is required.');
    expect(api.create).not.toHaveBeenCalled();
    component.toggleContract('ATTS001', true);
    component.toggleContract('ATTS002', true);
    expect(component.pickedContracts()).toEqual(['ATTS002']);
    component.save();
    expect(api.create).toHaveBeenCalledWith(jasmine.objectContaining({ clientId: 19, contractCd: 'ATTS002', includeField: 1, includeSubWhse: 0, activeInd: 'Y' }));
  });

  it('allows several contracts or none with the permission', () => {
    render({ mode: 'create' }, true);
    component.setClient('19');
    component.form.patchValue({ toEmail: 'ops@acuative.com', rptFreq: 'D', rptFormat: 'XLS' });
    component.toggleContract('ATTS001', true);
    component.toggleContract('ATTS002', true);
    component.save();
    expect(api.create).toHaveBeenCalledWith(jasmine.objectContaining({ contractCd: 'ATTS001,ATTS002' }));
  });

  it('rejects an invalid address in the e-mail lists', () => {
    render({ mode: 'create' });
    component.form.controls.bccEmail.setValue('x@acuative.com;nope');
    component.form.controls.bccEmail.markAsTouched();
    expect(component.errorOf('bccEmail', 'BCC Email')).toBe('Invalid Email Address: nope');
  });

  it('loads a record, clears the contract when the client changes and updates with the row version', () => {
    render({ mode: 'edit', recordId: 3 });
    expect(component.form.controls.rptFormat.value).toBe('XLS');
    expect(component.form.controls.includeSubWhse.value).toBe('Y');
    expect(component.pickedAttributes()).toEqual(['1-3']);
    component.save();
    expect(api.update).toHaveBeenCalledWith(3, jasmine.objectContaining({ contractCd: 'ATTS001', onlyShortages: 3, reportType: 2, rowVersion: 'rv' }));
    component.setClient('20');
    expect(component.pickedContracts()).toEqual([]);
  });
});
