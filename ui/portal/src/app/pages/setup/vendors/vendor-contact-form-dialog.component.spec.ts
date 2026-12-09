import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { PHONE_TYPE_TWICE_MESSAGE, VendorContactFormDialogComponent, VendorContactFormDialogData, nextPhoneType } from './vendor-contact-form-dialog.component';
import { VendorsApiService } from './vendors-api.service';
import { VendorContactDto, VendorCountryLookup } from './vendors.models';

const COUNTRIES: VendorCountryLookup[] = [{ countryCode: 'US', countryName: 'United States', zipMask: '00000-9999', phoneMask: '(000) 000-0000' }];

const CONTACT: VendorContactDto = {
  contactId: 100,
  vndrId: 5,
  contactFirstName: 'JANE',
  contactLastName: 'DOE',
  contactTypeCd: 'V-P',
  contactCountry: 'US',
  contactZip: '92618',
  activeInd: 'Y',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  lastUpdateUserName: '1 - Admin, Sys',
  rowVersion: 'AAAAAAAAB9E=',
  phones: [{ contactPhoneNumId: 9, contactPhoneTypeInd: 'P', contactPhoneNum: '9495551234', contactPhoneExt: null, rowVersion: 'AAAAAAAAB9A=' }],
};

describe('VendorContactFormDialogComponent', () => {
  let fixture: ComponentFixture<VendorContactFormDialogComponent>;
  let component: VendorContactFormDialogComponent;
  let api: jasmine.SpyObj<VendorsApiService>;
  let close: jasmine.Spy;

  function render(data: VendorContactFormDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [VendorContactFormDialogComponent],
      providers: [
        { provide: VendorsApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(VendorContactFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<VendorsApiService>('VendorsApiService', ['contact', 'countries', 'states', 'contactTypes', 'createContact', 'updateContact']);
    api.countries.and.returnValue(of(COUNTRIES));
    api.states.and.returnValue(of([]));
    api.contactTypes.and.returnValue(of([{ code: 'V-P', description: 'VENDOR PRIMARY' }]));
    api.contact.and.returnValue(of(CONTACT));
    api.createContact.and.returnValue(of(CONTACT));
    api.updateContact.and.returnValue(of(CONTACT));
    close = jasmine.createSpy('close');
  });

  it('adds phone rows with the first unused type, like the legacy grid', () => {
    expect(nextPhoneType([])).toBe('P');
    expect(nextPhoneType(['P'])).toBe('P2');
    expect(nextPhoneType(['P', 'P2'])).toBe('F');
    render({ mode: 'create', vndrId: 5 });
    component.addPhone();
    component.addPhone();
    expect(component.phones.controls.map((g) => g.controls.contactPhoneTypeInd.value)).toEqual(['P', 'P2']);
  });

  it('requires the names, the type and complete phone numbers, each phone type once', () => {
    render({ mode: 'create', vndrId: 5 });
    component.addPhone();
    component.addPhone();
    component.setPhoneType(1, 'P');
    component.save();
    expect(api.createContact).not.toHaveBeenCalled();
    expect(component.errorOf('contactFirstName', 'First Name')).toBe('First Name is required.');
    expect(component.errorOf('contactTypeCd', 'Contact Type')).toBe('Contact Type is required.');
    expect(component.phonesError()).toBe(PHONE_TYPE_TWICE_MESSAGE);
    component.phones.at(0).controls.contactPhoneNum.setValue('555');
    expect(component.phoneError(0)).toBe('Phone number must match (000) 000-0000.');
  });

  it('upper-cases the text boxes and sends the phone list', () => {
    render({ mode: 'create', vndrId: 5 });
    component.form.patchValue({ contactFirstName: 'jane', contactLastName: 'doe', contactTypeCd: 'V-P', titleDesc: 'buyer', contactEmailAddr: 'Jane@Acme.com' });
    component.addPhone();
    component.phones.at(0).controls.contactPhoneNum.setValue('(949) 555-1234');
    component.save();
    expect(api.createContact).toHaveBeenCalledWith(
      5,
      jasmine.objectContaining({
        contactFirstName: 'JANE',
        contactLastName: 'DOE',
        titleDesc: 'BUYER',
        contactEmailAddr: 'Jane@Acme.com',
        contactCountry: 'US',
        activeInd: 'Y',
        phones: [{ contactPhoneNumId: 0, contactPhoneTypeInd: 'P', contactPhoneNum: '(949) 555-1234', contactPhoneExt: null, rowVersion: null }],
      }),
    );
    expect(close).toHaveBeenCalledWith({ kind: 'saved', record: CONTACT });
  });

  it('edits a contact with the row versions it read, and deletes removed numbers', () => {
    render({ mode: 'edit', vndrId: 5, contactId: 100 });
    expect(component.phones.at(0).controls.contactPhoneNum.value).toBe('(949) 555-1234');
    component.removePhone(0);
    component.save();
    expect(api.updateContact).toHaveBeenCalledWith(5, 100, jasmine.objectContaining({ rowVersion: CONTACT.rowVersion, phones: [] }));
  });

  it('is read-only with the View permission', () => {
    const element = render({ mode: 'view', vndrId: 5, contactId: 100 });
    expect(component.form.disabled).toBeTrue();
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="contact-save"]')).toBeNull();
    expect(element.querySelector('[data-testid="contact-add-phone"]')).toBeNull();
  });
});
