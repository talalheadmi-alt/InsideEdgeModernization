import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import {
  PHONE_TYPE_TWICE_MESSAGE,
  SiteContactFormDialogComponent,
  SiteContactFormDialogData,
  nextPhoneType,
} from './site-contact-form-dialog.component';
import { SitesApiService } from './sites-api.service';
import { SiteContactDto, SiteCountryLookup } from './sites.models';

const COUNTRIES: SiteCountryLookup[] = [
  { countryCode: 'GB', countryName: 'UNITED KINGDOM', zipMask: 'CCCCCCCCC', phoneMask: '9999999999999999999', usTerritoryInd: 'N' },
  { countryCode: 'US', countryName: 'UNITED STATES', zipMask: '00000-9999', phoneMask: '(000) 000-0000', usTerritoryInd: 'Y' },
];

const CONTACT: SiteContactDto = {
  contactId: 110670,
  siteId: 645124,
  contactFirstName: 'JANE',
  contactLastName: 'DOE',
  contactTypeCd: 'S-P',
  contactCountry: 'US',
  contactZip: '92618',
  contactCity: 'IRVINE',
  contactState: 'CA',
  activeInd: 'Y',
  lastUpdateUserId: 14793,
  lastUpdateDt: '2026-12-06T12:37:41',
  lastUpdateUserName: '14793 - Admi, Talha',
  rowVersion: 'AAAAAAAAB9I=',
  phones: [{ contactPhoneNumId: 7, contactPhoneTypeInd: 'P', contactPhoneNum: '9495551234', contactPhoneExt: '12', rowVersion: 'AAAAAAAAB9M=' }],
};

describe('SiteContactFormDialogComponent', () => {
  let fixture: ComponentFixture<SiteContactFormDialogComponent>;
  let component: SiteContactFormDialogComponent;
  let api: jasmine.SpyObj<SitesApiService>;
  let close: jasmine.Spy;

  function render(data: SiteContactFormDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [SiteContactFormDialogComponent],
      providers: [
        { provide: SitesApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(SiteContactFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<SitesApiService>('SitesApiService', ['contact', 'contactTypes', 'countries', 'createContact', 'updateContact', 'lookupZip']);
    api.countries.and.returnValue(of(COUNTRIES));
    api.contactTypes.and.returnValue(of([{ code: 'S-P', description: 'SITE PRIMARY' }, { code: 'S-S', description: 'SITE SECONDARY' }]));
    api.contact.and.returnValue(of(CONTACT));
    api.createContact.and.returnValue(of(CONTACT));
    api.updateContact.and.returnValue(of(CONTACT));
    api.lookupZip.and.returnValue(of({ zip: '92618', cities: [{ city: 'IRVINE', state: 'CA', preferred: true }], zone: 12, zoneDesc: 'WEST', dispatchZone: 5 }));
    close = jasmine.createSpy('close');
  });

  it('starts a new contact with country US and Active checked, and requires the legacy fields', () => {
    render({ mode: 'create', siteId: 645124 });
    expect(component.form.controls.contactCountry.value).toBe('US');
    expect(component.form.controls.activeInd.value).toBe('Y');
    component.save();
    expect(api.createContact).not.toHaveBeenCalled();
    expect(component.errorOf('contactFirstName', 'First Name')).toBe('First Name is required.');
    expect(component.errorOf('contactLastName', 'Last Name')).toBe('Last Name is required.');
    expect(component.errorOf('contactTypeCd', 'Contact Type')).toBe('Contact Type is required.');
  });

  it('saves a new contact upper case with its phone numbers and the zip of the zip lookup', () => {
    render({ mode: 'create', siteId: 645124 });
    component.form.patchValue({ contactFirstName: 'john', contactLastName: 'smith', titleDesc: 'manager', contactEmailAddr: 'John@Acme.com', contactZip: '92618-1234' });
    component.setType('S-S');
    component.onZipBlur();
    expect(api.lookupZip).toHaveBeenCalledWith('926181234', 'US');
    expect(component.form.controls.contactCity.value).toBe('IRVINE');
    component.addPhone();
    component.addPhone();
    expect(component.phones.controls.map((p) => p.controls.contactPhoneTypeInd.value)).toEqual(['P', 'P2']);
    component.phones.at(0).patchValue({ contactPhoneNum: '(949) 555-1234' });
    component.phones.at(1).patchValue({ contactPhoneNum: '9495550000' });
    const input = document.createElement('input');
    input.value = 'x12';
    component.onExtensionInput({ target: input } as unknown as Event, 0);
    component.save();
    expect(api.createContact).toHaveBeenCalledWith(
      645124,
      jasmine.objectContaining({
        contactFirstName: 'JOHN',
        contactLastName: 'SMITH',
        contactTypeCd: 'S-S',
        titleDesc: 'MANAGER',
        contactEmailAddr: 'John@Acme.com',
        contactZip: '926181234',
        contactCity: 'IRVINE',
        contactState: 'CA',
        contactCountry: 'US',
        activeInd: 'Y',
        rowVersion: null,
        phones: [
          { contactPhoneNumId: 0, contactPhoneTypeInd: 'P', contactPhoneNum: '(949) 555-1234', contactPhoneExt: '12', rowVersion: null },
          { contactPhoneNumId: 0, contactPhoneTypeInd: 'P2', contactPhoneNum: '9495550000', contactPhoneExt: null, rowVersion: null },
        ],
      }),
    );
    expect(close).toHaveBeenCalledWith(jasmine.objectContaining({ kind: 'saved' }));
  });

  it('uses each phone type once and checks the numbers against the country mask', () => {
    render({ mode: 'create', siteId: 645124 });
    expect(nextPhoneType(['P', 'P2'])).toBe('F');
    component.addPhone();
    component.addPhone();
    component.setPhoneType(1, 'P');
    expect(component.phonesError()).toBe(PHONE_TYPE_TWICE_MESSAGE);
    component.phones.at(0).controls.contactPhoneNum.setValue('555-1234');
    component.phones.at(0).controls.contactPhoneNum.markAsTouched();
    expect(component.phoneError(0)).toBe('Enter a valid phone number. The format for this country is (000) 000-0000.');
    component.removePhone(1);
    expect(component.phonesError()).toBeNull();
  });

  it('checks the e-mail list and an entered zip', () => {
    render({ mode: 'create', siteId: 645124 });
    component.form.patchValue({ contactEmailAddr: 'a@b.com,not-an-email', contactZip: '9261' });
    component.form.markAllAsTouched();
    expect(component.errorOf('contactEmailAddr', 'Email Address')).toBe('Invalid email address: not-an-email.');
    expect(component.errorOf('contactZip', 'Zip Code')).toBe('Enter a valid zip code. The format for this country is 00000-9999.');
  });

  it('edits a contact with the row versions it read and reports a change by another user', () => {
    const element = render({ mode: 'edit', siteId: 645124, contactId: 110670 });
    expect(element.textContent).toContain('14793 - Admi, Talha');
    expect(component.phones.at(0).controls.contactPhoneNum.value).toBe('(949) 555-1234');
    component.form.controls.contactLastName.setValue('SMITH');
    component.save();
    expect(api.updateContact).toHaveBeenCalledWith(
      645124,
      110670,
      jasmine.objectContaining({
        rowVersion: 'AAAAAAAAB9I=',
        phones: [{ contactPhoneNumId: 7, contactPhoneTypeInd: 'P', contactPhoneNum: '(949) 555-1234', contactPhoneExt: '12', rowVersion: 'AAAAAAAAB9M=' }],
      }),
    );
    api.updateContact.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    component.save();
    expect(component.conflict()).toBeTrue();
  });

  it('is read-only in view mode', () => {
    const element = render({ mode: 'view', siteId: 645124, contactId: 110670 });
    expect(component.form.disabled).toBeTrue();
    expect(element.querySelector('[data-testid="site-contact-save"]')).toBeNull();
    component.addPhone();
    expect(component.phones.length).toBe(1);
  });
});
