import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { NONE, evaluateRules, formatLegacyDateTime, phoneMatchesMask, zipMatchesMask, employeeOptions, defaultCountry } from './warehouse-form.rules';
import {
  DISCARD_CHANGES_MESSAGE,
  PARENT_WAREHOUSE_CONFIRMATION,
  WarehouseFormDialogComponent,
  WarehouseFormDialogData,
} from './warehouse-form-dialog.component';
import { WarehousesApiService } from './warehouses-api.service';
import { CountryLookup, EmployeeLookup, WarehouseDto } from './warehouses.models';

const COUNTRIES: CountryLookup[] = [
  { countryCode: 'CA', countryName: 'Canada', zipMask: 'L0L 0L0', phoneMask: null, stateReqInd: 'Y' },
  { countryCode: 'US', countryName: 'United States', zipMask: '00000-9999', phoneMask: '(000) 000-0000', stateReqInd: 'Y' },
  { countryCode: 'GB', countryName: 'United Kingdom', zipMask: null, phoneMask: null, stateReqInd: 'N' },
];

const EMPLOYEES: EmployeeLookup[] = [
  { empId: 10, empName: 'Smith, Ann', empTypeCd: 'TECH', activeInd: 'Y' },
  { empId: 10, empName: 'Smith, Ann', empTypeCd: 'ADMIN', activeInd: 'Y' },
  { empId: 20, empName: 'Jones, Bob', empTypeCd: 'SALES', activeInd: 'Y' },
];

const RECORD: WarehouseDto = {
  whseId: 5,
  whseLocation: 'DALLAS',
  whseDesc: 'MAIN',
  whseAddr1: '1 ELM ST',
  whseAddr2: null,
  whseCity: 'DALLAS',
  whseState: 'TX',
  whseZip: '75001',
  whsePhoneNum: '(214) 555-0100',
  whseCountry: 'US',
  activeInd: 'Y',
  parentWhseId: null,
  testroomInd: 'N',
  empId: 10,
  depotInd: 'Y',
  comments: null,
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'AAAAAAAAB9E=',
  employeeName: 'Smith, Ann',
  parentWhseDesc: null,
  lastUpdateUserName: 'Admin, Sys',
};

describe('warehouse form rules', () => {
  it('checks phone and zip masks', () => {
    expect(phoneMatchesMask('(214) 555-0100', '(000) 000-0000')).toBeTrue();
    expect(phoneMatchesMask('2145550100', '(000) 000-0000')).toBeTrue();
    expect(phoneMatchesMask('214555', '(000) 000-0000')).toBeFalse();
    // "9" is an optional digit: the phone mask of most countries accepts a short number.
    expect(phoneMatchesMask('+44 20 7946 0958', '9999999999999999999')).toBeTrue();
    expect(zipMatchesMask('75001', '00000-9999')).toBeTrue();
    expect(zipMatchesMask('750011234', '00000-9999')).toBeTrue();
    expect(zipMatchesMask('7500', '00000-9999')).toBeFalse();
    expect(zipMatchesMask('K1A 0B1', 'L0L 0L0')).toBeTrue();
    expect(zipMatchesMask('SW1A 1AA', 'CCCCCCCCC')).toBeTrue();
    expect(zipMatchesMask('anything', null)).toBeTrue();
  });

  it('dedupes employees and filters TECH rows for depots', () => {
    expect(employeeOptions(EMPLOYEES, false)).toEqual([
      { value: '10', label: '10 - Smith, Ann' },
      { value: '20', label: '20 - Jones, Bob' },
    ]);
    expect(employeeOptions(EMPLOYEES, true)).toEqual([{ value: '10', label: '10 - Smith, Ann' }]);
  });

  it('defaults to the US country of the lookup', () => {
    expect(defaultCountry(COUNTRIES)).toBe('US');
    expect(defaultCountry([{ countryCode: 'USA', countryName: 'United States' }])).toBe('USA');
  });

  it('applies the depot, test room and parent rules', () => {
    const base = { whseId: 5, empId: NONE, parentWhseId: NONE, testroomInd: 'N', depotInd: 'N', depotAllowed: false };
    expect(evaluateRules(base)).toEqual({});
    expect(evaluateRules({ ...base, depotInd: 'Y', testroomInd: 'Y', parentWhseId: '3' })['depotInd']).toContain('both');
    expect(evaluateRules({ ...base, depotInd: 'Y' })['depotInd']).toContain('requires an employee');
    expect(evaluateRules({ ...base, testroomInd: 'Y' })['testroomInd']).toContain('parent');
    expect(evaluateRules({ ...base, parentWhseId: '5' })['parentWhseId']).toContain('own parent');
  });

  it('formats dates the legacy way', () => {
    expect(formatLegacyDateTime('2024-12-25T14:05:00')).toBe('12/25/2024 02:05 PM');
    expect(formatLegacyDateTime('2024-01-02T00:30:00')).toBe('01/02/2024 12:30 AM');
  });
});

describe('WarehouseFormDialogComponent', () => {
  let fixture: ComponentFixture<WarehouseFormDialogComponent>;
  let component: WarehouseFormDialogComponent;
  let api: jasmine.SpyObj<WarehousesApiService>;
  let close: jasmine.Spy;
  let confirm: jasmine.Spy;
  let success: jasmine.Spy;

  function render(data: WarehouseFormDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [WarehouseFormDialogComponent],
      providers: [
        { provide: WarehousesApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm } },
      ],
    });
    success = spyOn(TestBed.inject(ToastService), 'success').and.returnValue(1);
    fixture = TestBed.createComponent(WarehouseFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  function fillValidNew(): void {
    component.form.patchValue({ whseDesc: 'NEW', whseLocation: 'AUSTIN', whseZip: '78701', whsePhoneNum: '5125550100' });
    component.setSelect('whseState', 'TX');
    fixture.detectChanges();
  }

  beforeEach(() => {
    close = jasmine.createSpy('close');
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    api = jasmine.createSpyObj<WarehousesApiService>('WarehousesApiService', ['get', 'create', 'update', 'parentWarehouses', 'employees', 'countries', 'states']);
    api.parentWarehouses.and.returnValue(of([{ whseId: 3, whseDesc: 'NORTH' }, { whseId: 5, whseDesc: 'MAIN' }]));
    api.employees.and.returnValue(of(EMPLOYEES));
    api.countries.and.returnValue(of(COUNTRIES));
    api.states.and.returnValue(of([{ stateCode: 'TX', stateName: 'Texas', country: 'US' }]));
    api.get.and.returnValue(of(RECORD));
    api.create.and.callFake((body) => of({ ...RECORD, ...body, whseId: 99 } as WarehouseDto));
    api.update.and.callFake((_id, body) => of({ ...RECORD, ...body } as WarehouseDto));
  });

  it('opens a new warehouse with the legacy defaults', () => {
    const element = render({ mode: 'create' });
    const value = component.form.getRawValue();
    expect(value.whseCountry).toBe('US');
    expect(value.activeInd).toBe('Y');
    expect(value.testroomInd).toBe('N');
    expect(value.depotInd).toBe('N');
    expect(value.empId).toBe(NONE);
    expect(value.parentWhseId).toBe(NONE);
    expect(value.whseId).toBe('');
    expect(api.states).toHaveBeenCalledWith('US');
    expect(component.phoneMask()).toBe('(000) 000-0000');
    expect(element.textContent).toContain('Warehouse Description');
    expect(element.textContent).toContain('Test Room Indicator');
    expect(element.querySelector('[data-testid="warehouse-updated-by"]')).toBeNull();
  });

  it('requires the fields the server requires', () => {
    render({ mode: 'create' });
    component.save();
    fixture.detectChanges();
    expect(component.errorOf('whseDesc', 'Warehouse Description')).toBe('Warehouse Description is required.');
    expect(component.errorOf('whseZip', 'Zip')).toBe('Zip is required.');
    expect(component.errorOf('whseState', 'State')).toBe('State is required.');
    expect(api.create).not.toHaveBeenCalled();
  });

  it('rejects < and > and an incomplete phone number', () => {
    render({ mode: 'create' });
    fillValidNew();
    component.form.patchValue({ whseDesc: 'A<B', whsePhoneNum: '555' });
    component.save();
    expect(component.errorOf('whseDesc', 'Warehouse Description')).toBe('Do not use the characters < or >.');
    expect(component.errorOf('whsePhoneNum', 'Phone Number')).toContain('(000) 000-0000');
    expect(api.create).not.toHaveBeenCalled();
  });

  it('asks before saving a parent warehouse and sends NONE as null', () => {
    render({ mode: 'create' });
    fillValidNew();
    component.save();
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: PARENT_WAREHOUSE_CONFIRMATION }));
    const body = api.create.calls.mostRecent().args[0];
    expect(body.empId).toBeNull();
    expect(body.parentWhseId).toBeNull();
    expect(body.whseState).toBe('TX');
    expect(success).toHaveBeenCalledWith('Record saved successfully.');
    expect(close).toHaveBeenCalledWith(jasmine.objectContaining({ kind: 'saved' }));
  });

  it('does not save when the parent warehouse question is answered No', () => {
    confirm.and.returnValue(of(false));
    render({ mode: 'create' });
    fillValidNew();
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    expect(close).not.toHaveBeenCalled();
  });

  it('keeps Depot off without a TECH employee or with a parent', () => {
    render({ mode: 'create' });
    expect(component.form.controls.depotInd.disabled).toBeTrue();
    component.setSelect('empId', '20');
    expect(component.form.controls.depotInd.disabled).toBeTrue();
    component.setSelect('empId', '10');
    expect(component.form.controls.depotInd.enabled).toBeTrue();
    component.form.controls.depotInd.setValue('Y');
    expect(component.employeeChoices().map((o) => o.value)).toEqual([NONE, '10']);
    component.setSelect('parentWhseId', '3');
    expect(component.form.controls.depotInd.value).toBe('N');
    expect(component.form.controls.depotInd.disabled).toBeTrue();
  });

  it('requires a parent for a test room', () => {
    render({ mode: 'create' });
    fillValidNew();
    component.form.controls.testroomInd.setValue('Y');
    component.save();
    expect(component.errorOf('testroomInd', 'Test Room Indicator')).toContain('parent');
    expect(api.create).not.toHaveBeenCalled();
  });

  it('loads a warehouse for edit, excludes it from the parents and sends the row version back', () => {
    const element = render({ mode: 'edit', whseId: 5 });
    expect(api.get).toHaveBeenCalledWith(5);
    expect(component.form.getRawValue().whseId).toBe('5');
    expect(component.parentOptions().map((o) => o.value)).toEqual([NONE, '3']);
    expect(element.querySelector('[data-testid="warehouse-updated-by"]')!.textContent).toContain('Admin, Sys');
    expect(element.querySelector('[data-testid="warehouse-updated-at"]')!.textContent).toContain('12/25/2024 02:05 PM');

    component.form.controls.comments.setValue('note');
    component.save();
    expect(confirm).not.toHaveBeenCalled();
    const [id, body] = api.update.calls.mostRecent().args;
    expect(id).toBe(5);
    expect(body.rowVersion).toBe('AAAAAAAAB9E=');
    expect(body.empId).toBe(10);
    expect(body.depotInd).toBe('Y');
    expect(success).toHaveBeenCalledWith('Record updated successfully.');
  });

  it('opens read-only without the Update permission', () => {
    const element = render({ mode: 'view', whseId: 5 });
    expect(component.form.disabled).toBeTrue();
    expect(element.querySelector('[data-testid="warehouse-save"]')).toBeNull();
    expect(element.querySelector('[data-testid="warehouse-cancel"]')!.textContent).toContain('Close');
  });

  it('shows server validation messages under the fields and a summary for the rest', () => {
    api.update.and.returnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { code: 'validation.failed', errors: { empId: ['Employee is not valid.'], other: ['Something else.'] } },
          }),
      ),
    );
    const element = render({ mode: 'edit', whseId: 5 });
    component.save();
    fixture.detectChanges();
    expect(component.errorOf('empId', 'Employee')).toBe('Employee is not valid.');
    expect(element.querySelector('[data-testid="warehouse-error"]')!.textContent).toContain('Something else.');
  });

  it('offers a reload after a concurrency conflict', () => {
    api.update.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    const element = render({ mode: 'edit', whseId: 5 });
    component.save();
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="warehouse-conflict"]')!.textContent).toContain('changed by another user');
    element.querySelector<HTMLButtonElement>('[data-testid="warehouse-reload"]')!.click();
    expect(api.get).toHaveBeenCalledTimes(2);
  });

  it('asks before discarding unsaved changes', () => {
    confirm.and.returnValue(of(false));
    render({ mode: 'edit', whseId: 5 });
    component.form.controls.comments.setValue('changed');
    component.form.markAsDirty();
    component.requestClose();
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: DISCARD_CHANGES_MESSAGE }));
    expect(close).not.toHaveBeenCalled();
  });

  it('closes at once without changes', () => {
    render({ mode: 'edit', whseId: 5 });
    component.requestClose();
    expect(confirm).not.toHaveBeenCalled();
    expect(close).toHaveBeenCalled();
  });

  it('closes with "missing" when the warehouse no longer exists', () => {
    api.get.and.returnValue(throwError(() => new HttpErrorResponse({ status: 404 })));
    render({ mode: 'edit', whseId: 5 });
    expect(close).toHaveBeenCalledWith({ kind: 'missing' });
  });
});
