import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject, of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { VendorEmployeesDialogComponent } from './vendor-employees-dialog.component';
import { VendorFormDialogComponent, VendorFormDialogData, fedTaxIdValidator, formatLegacyDate } from './vendor-form-dialog.component';
import { VendorsApiService } from './vendors-api.service';
import { VendorCountryLookup, VendorDto } from './vendors.models';
import { FormControl } from '@angular/forms';

const COUNTRIES: VendorCountryLookup[] = [
  { countryCode: 'GB', countryName: 'United Kingdom', zipMask: 'CCCCCCCCC', phoneMask: '9999999999999999999' },
  { countryCode: 'US', countryName: 'United States', zipMask: '00000-9999', phoneMask: '(000) 000-0000' },
];

const RECORD: VendorDto = {
  vndrId: 449279,
  vndrName: 'ACME PARTS',
  vndrZip: '926181234',
  vndrCountry: 'US',
  vndrPhoneNum: '9495551234',
  activeInd: 'Y',
  termsCd: 'NET 30',
  enteredDt: '2016-04-20T00:00:00',
  vndrTypeCd: 'L',
  vndrTypeDesc: 'LABOR ONLY',
  fedTaxId: '123456789',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'AAAAAAAAB9E=',
  lastUpdateUserName: '1 - Admin, Sys',
};

describe('VendorFormDialogComponent', () => {
  let fixture: ComponentFixture<VendorFormDialogComponent>;
  let component: VendorFormDialogComponent;
  let api: jasmine.SpyObj<VendorsApiService>;
  let close: jasmine.Spy;
  let openDialog: jasmine.Spy;

  function render(data: VendorFormDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [VendorFormDialogComponent],
      providers: [
        { provide: VendorsApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(VendorFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  function fill(): void {
    component.form.patchValue({ vndrName: 'acme', vndrTypeCd: 'L', termsCd: 'NET 30', vndrZip: '92618-1234', vndrPhoneNum: '(949) 555-1234' });
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<VendorsApiService>('VendorsApiService', ['get', 'create', 'update', 'countries', 'states', 'vendorTypes', 'terms', 'options']);
    api.countries.and.returnValue(of(COUNTRIES));
    api.states.and.returnValue(of([{ stateCode: 'CA', stateName: 'California', country: 'US' }]));
    api.vendorTypes.and.returnValue(of([{ code: 'L', description: 'LABOR ONLY' }, { code: 'P', description: 'PRODUCT ONLY' }]));
    api.terms.and.returnValue(of([{ code: 'NET 30', description: 'NET 30 DAYS' }]));
    api.options.and.returnValue(of({ employeePermission: 'Update', contactPermission: 'Update' }));
    api.get.and.returnValue(of(RECORD));
    api.create.and.returnValue(of(RECORD));
    api.update.and.returnValue(of(RECORD));
    close = jasmine.createSpy('close');
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
  });

  it('starts a new vendor with country US, Active checked and today as the entered date (legacy AddVendor)', () => {
    const element = render({ mode: 'create' });
    expect(component.form.controls.vndrCountry.value).toBe('US');
    expect(component.form.controls.activeInd.value).toBe('Y');
    expect(api.states).toHaveBeenCalledWith('US');
    expect(element.querySelector('[data-testid="vendor-entered"]')!.textContent).toBe(formatLegacyDate(new Date()));
    expect(element.querySelector('[data-testid="vendor-open-contacts"]')).toBeNull();
  });

  it('requires the legacy mandatory fields', () => {
    render({ mode: 'create' });
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    expect(component.errorOf('vndrName', 'Vendor Name')).toBe('Vendor Name is required.');
    expect(component.errorOf('vndrTypeCd', 'Vendor Type')).toBe('Vendor Type is required.');
    expect(component.errorOf('termsCd', 'Terms')).toBe('Terms is required.');
    expect(component.errorOf('vndrZip', 'Zip')).toBe('Zip is required.');
    expect(component.errorOf('vndrPhoneNum', 'Phone')).toBe('Phone is required.');
  });

  it('checks the zip and phone masks of the country and the e-mail lists', () => {
    render({ mode: 'create' });
    fill();
    component.form.patchValue({ vndrZip: '9261', vndrPhoneNum: '555-1234', vndrEmail: 'a@b.com,bad' });
    component.form.markAllAsTouched();
    expect(component.errorOf('vndrZip', 'Zip')).toBe('Zip must match 00000-9999.');
    expect(component.errorOf('vndrPhoneNum', 'Phone')).toBe('Phone number must match (000) 000-0000.');
    expect(component.errorOf('vndrEmail', 'Email')).toBe('Invalid email address: bad.');
    component.setCountryValue('GB');
    component.form.patchValue({ vndrZip: 'SW1A 1AA', vndrPhoneNum: '+44 20 7946 0958' });
    expect(component.errorOf('vndrZip', 'Zip')).toBeNull();
    expect(component.errorOf('vndrPhoneNum', 'Phone')).toBeNull();
  });

  it('upper-cases the text, drops the mask separators and creates the vendor', () => {
    render({ mode: 'create' });
    fill();
    component.form.patchValue({ vndrAddr1: ' 1 main st ', fedTaxId: '12-3456789', vndrOrdEmail: ' po@acme.com ' });
    component.save();
    expect(api.create).toHaveBeenCalledWith(
      jasmine.objectContaining({
        vndrName: 'ACME',
        vndrAddr1: '1 MAIN ST',
        vndrZip: '926181234',
        fedTaxId: '123456789',
        vndrOrdEmail: 'po@acme.com',
        vndrState: null,
        vndrCountry: 'US',
        activeInd: 'Y',
      }),
    );
    expect(close).toHaveBeenCalledWith({ kind: 'saved', record: RECORD });
  });

  it('shows the stored values in the shape of the masks and updates with the row version', () => {
    api.update.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render({ mode: 'edit', vndrId: 449279 });
    expect(component.form.controls.vndrZip.value).toBe('92618-1234');
    expect(component.form.controls.vndrPhoneNum.value).toBe('(949) 555-1234');
    expect(component.form.controls.fedTaxId.value).toBe('12-3456789');
    component.form.controls.vndrName.setValue('ACME GROUP');
    component.save();
    expect(api.update).toHaveBeenCalledWith(449279, jasmine.objectContaining({ vndrName: 'ACME GROUP', rowVersion: RECORD.rowVersion }));
    expect(component.conflict()).toBeTrue();
  });

  it('shows server field errors under the fields', () => {
    api.update.and.returnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { code: 'validation.failed', errors: { vndrTypeCd: ['Employees are assigned to this vendor, so its type cannot be changed to Product Only.'] } },
          }),
      ),
    );
    render({ mode: 'edit', vndrId: 449279 });
    component.form.controls.vndrTypeCd.setValue('P');
    component.save();
    expect(component.errorOf('vndrTypeCd', 'Vendor Type')).toContain('Product Only');
  });

  it('opens the Vendor Employee popup of a saved vendor, but not for Product Only', () => {
    const element = render({ mode: 'edit', vndrId: 449279 });
    fixture.detectChanges();
    (element.querySelector('[data-testid="vendor-open-employees"]') as HTMLButtonElement).click();
    expect(openDialog.calls.mostRecent().args[0]).toBe(VendorEmployeesDialogComponent);
    component.record.set({ ...RECORD, vndrTypeCd: 'P' });
    expect(component.canOpenEmployees()).toBeFalse();
    expect(component.canOpenContacts()).toBeTrue();
  });

  it('is read-only without Update', () => {
    const element = render({ mode: 'view', vndrId: 449279 });
    expect(component.form.disabled).toBeTrue();
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="vendor-save"]')).toBeNull();
    expect(element.textContent).toContain('1 - Admin, Sys');
    expect(element.querySelector('[data-testid="vendor-entered"]')!.textContent).toBe('04/20/2016');
  });

  it('accepts a federal tax ID of up to nine digits', () => {
    const validate = fedTaxIdValidator();
    expect(validate(new FormControl('12-3456789'))).toBeNull();
    expect(validate(new FormControl(''))).toBeNull();
    expect(validate(new FormControl('12-34A6789'))).toEqual({ fedTaxId: true });
    expect(validate(new FormControl('1234567890'))).toEqual({ fedTaxId: true });
  });
});
