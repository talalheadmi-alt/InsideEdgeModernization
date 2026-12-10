import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject, of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { SiteCommentsDialogComponent } from './site-comments-dialog.component';
import { SiteContactsDialogComponent } from './site-contacts-dialog.component';
import { LOCKED_READ_ONLY_MESSAGE, LOCKED_UNLOCK_MESSAGE, SiteFormDialogComponent, SiteFormDialogData } from './site-form-dialog.component';
import { SiteHistoryDialogComponent } from './site-history-dialog.component';
import { SitesApiService } from './sites-api.service';
import { SiteClientCodes, SiteCountryLookup, SiteDto, SiteOptions, SiteZipLookup } from './sites.models';

const COUNTRIES: SiteCountryLookup[] = [
  { countryCode: 'CA', countryName: 'CANADA', zipMask: 'L0L 0L0', phoneMask: '(000) 000-0000', usTerritoryInd: 'N' },
  { countryCode: 'GB', countryName: 'UNITED KINGDOM', zipMask: 'CCCCCCCCC', phoneMask: '9999999999999999999', usTerritoryInd: 'N' },
  { countryCode: 'US', countryName: 'UNITED STATES', zipMask: '00000-9999', phoneMask: '(000) 000-0000', usTerritoryInd: 'Y' },
];

const NO_CLIENT_CODES: SiteClientCodes = {
  statuses: [
    { code: 'N', description: 'NORMAL', defaultInd: 'N' },
    { code: 'NEW', description: 'NEW', defaultInd: 'N' },
  ],
  types: [
    { code: 'STE', description: 'SITE', defaultInd: 'N' },
    { code: 'STO', description: 'STORE', defaultInd: 'N' },
  ],
  businesses: [],
  defaultStatusCd: 'N',
  defaultSiteTypeCd: 'STE',
};

const CLIENT_CODES: SiteClientCodes = {
  statuses: [
    { code: 'C', description: 'CHRONIC', defaultInd: 'N' },
    { code: 'W', description: 'WATCH', defaultInd: 'Y' },
  ],
  types: [{ code: 'RET', description: 'RETAIL STORE', defaultInd: 'Y' }],
  businesses: [{ siteBusinessId: 5, description: 'BANNER A' }],
  defaultStatusCd: 'W',
  defaultSiteTypeCd: 'RET',
};

const IRVINE: SiteZipLookup = { zip: '92618', cities: [{ city: 'IRVINE', state: 'CA', preferred: true }], zone: 12, zoneDesc: 'WEST', dispatchZone: 5 };

function site(overrides: Partial<SiteDto> = {}): SiteDto {
  return {
    siteId: 645122,
    siteName: 'BURLINGTON STORES',
    siteAddr1: '1 MAIN ST',
    siteCity: 'IRVINE',
    siteState: 'CA',
    siteZip: '926181234',
    siteCountry: 'US',
    usTerritoryInd: 'Y',
    sitePhoneNum: '9495551234',
    storeNum: '1206',
    statusCd: 'N',
    siteTypeCd: 'STE',
    activeInd: 'Y',
    siteLockedInd: 'N',
    zone: 12,
    zoneDesc: 'WEST',
    dispatchZone: 5,
    latitude: '33.68',
    longitude: '-117.77',
    enteredBy: 10212,
    enteredByName: '10212 - Doe, John',
    createdDt: '2026-09-28T10:13:28',
    lastUpdateUserId: 1,
    lastUpdateUserName: '1 - Admin, Sys',
    lastUpdateDt: '2026-09-28T14:05:00',
    rowVersion: 'AAAAAAAAB9E=',
    ...overrides,
  };
}

describe('SiteFormDialogComponent', () => {
  let fixture: ComponentFixture<SiteFormDialogComponent>;
  let component: SiteFormDialogComponent;
  let api: jasmine.SpyObj<SitesApiService>;
  let close: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let options: SiteOptions;

  function render(data: SiteFormDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [SiteFormDialogComponent],
      providers: [
        { provide: SitesApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(SiteFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  function fill(): void {
    component.form.patchValue({ siteName: 'acme', siteAddr1: '1 main st', siteZip: '92618-1234', siteCity: 'irvine', siteState: 'ca', sitePhoneNum: '(949) 555-1234' });
  }

  beforeEach(() => {
    options = { editLockedSitesPermission: 'None' };
    api = jasmine.createSpyObj<SitesApiService>('SitesApiService', ['get', 'create', 'update', 'countries', 'clients', 'options', 'clientCodes', 'lookupZip']);
    api.countries.and.returnValue(of(COUNTRIES));
    api.clients.and.returnValue(of([{ clientId: 6388, clientUid: '6388', clientName: '4C FOODS', locationPrefix: '4CF' }]));
    api.options.and.callFake(() => of(options));
    api.clientCodes.and.callFake((uid?: string | null) => of(uid ? CLIENT_CODES : NO_CLIENT_CODES));
    api.lookupZip.and.returnValue(of(IRVINE));
    api.get.and.returnValue(of(site()));
    api.create.and.returnValue(of(site()));
    api.update.and.returnValue(of(site()));
    close = jasmine.createSpy('close');
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
  });

  it('starts a new site with country US, Active checked, not locked and the default status and type (legacy btnNew_Click)', () => {
    const element = render({ mode: 'create' });
    const controls = component.form.controls;
    expect(controls.siteCountry.value).toBe('US');
    expect(controls.activeInd.value).toBe('Y');
    expect(controls.siteLockedInd.value).toBe('N');
    expect(controls.statusCd.value).toBe('N');
    expect(controls.siteTypeCd.value).toBe('STE');
    expect(api.clientCodes).toHaveBeenCalledWith(undefined);
    expect(controls.siteLockedInd.disabled).toBeTrue();
    expect(controls.caLocationCd.disabled).toBeTrue();
    expect(controls.incidentEmails.disabled).toBeTrue();
    expect(element.querySelector('[data-testid="site-open-contacts"]')).toBeNull();
    expect(element.querySelector('[data-testid="site-open-comments"]')).toBeNull();
    expect(element.querySelector('[data-testid="site-open-history"]')).toBeNull();
  });

  it('requires the legacy mandatory fields', () => {
    render({ mode: 'create' });
    component.form.controls.statusCd.setValue('');
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    expect(component.errorOf('siteName', 'Site Name')).toBe('Site Name is required.');
    expect(component.errorOf('siteAddr1', 'Address 1')).toBe('Address 1 is required.');
    expect(component.errorOf('siteZip', 'Zip Code')).toBe('Zip Code is required.');
    expect(component.errorOf('statusCd', 'Site Status')).toBe('Site Status is required.');
    expect(component.formError()).toBe('Check the highlighted fields.');
  });

  it('checks the zip and phone of the country and the characters the legacy boxes refuse', () => {
    render({ mode: 'create' });
    fill();
    component.form.patchValue({ siteZip: '926181', sitePhoneNum: '555-1234', siteName: 'ACME <B>', storeNum: '12/3', custSiteCd: 'A@B' });
    component.form.markAllAsTouched();
    expect(component.errorOf('siteZip', 'Zip Code')).toBe('A zip code of this country has 5 or 9 digits.');
    expect(component.errorOf('sitePhoneNum', 'Phone')).toBe('Enter a valid phone number. The format for this country is (000) 000-0000.');
    expect(component.errorOf('siteName', 'Site Name')).toBe('Do not use the characters < or >.');
    expect(component.errorOf('storeNum', 'Store #')).toBe('Use only letters, digits, spaces and the characters - . _');
    expect(component.errorOf('custSiteCd', 'Site Code')).toBe('Use only letters, digits, spaces and the characters - . _');
    component.form.patchValue({ siteZip: '9261' });
    expect(component.errorOf('siteZip', 'Zip Code')).toBe('Enter a valid zip code. The format for this country is 00000-9999.');
    component.form.patchValue({ sitePhoneNum: '' });
    expect(component.errorOf('sitePhoneNum', 'Phone')).toBeNull();
  });

  it('another country changes the masks and clears the zip, city and state', () => {
    render({ mode: 'create' });
    fill();
    component.setCountry('GB');
    expect(component.form.controls.siteZip.value).toBe('');
    expect(component.form.controls.siteCity.value).toBe('');
    expect(component.zipMask()).toBe('CCCCCCCCC');
    expect(component.zipLookupCountry()).toBeFalse();
    component.form.patchValue({ siteZip: 'SW1A 1AA', sitePhoneNum: '442079460958' });
    component.form.markAllAsTouched();
    expect(component.errorOf('siteZip', 'Zip Code')).toBeNull();
    expect(component.errorOf('sitePhoneNum', 'Phone')).toBeNull();
    component.onZipBlur();
    expect(api.lookupZip).not.toHaveBeenCalled();
  });

  it('looks a changed zip up and takes its city, state, Region and Zone (legacy zipLeave)', () => {
    const element = render({ mode: 'create' });
    component.form.patchValue({ siteZip: '92618' });
    component.onZipBlur();
    component.onZipBlur();
    expect(api.lookupZip).toHaveBeenCalledOnceWith('92618', 'US');
    expect(component.form.controls.siteCity.value).toBe('IRVINE');
    expect(component.form.controls.siteState.value).toBe('CA');
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="site-region"]')!.textContent!.trim()).toBe('WEST');
    expect(element.querySelector('[data-testid="site-zone"]')!.textContent!.trim()).toBe('5');
  });

  it('needs one of the cities of a zip with several cities', () => {
    api.lookupZip.and.returnValue(
      of({
        zip: '10001',
        cities: [
          { city: 'EMPIRE STATE', state: 'NY', preferred: false },
          { city: 'NEW YORK', state: 'NY', preferred: true },
        ],
        zone: 1,
        zoneDesc: 'NORTHEAST',
        dispatchZone: 2,
      }),
    );
    render({ mode: 'create' });
    component.form.patchValue({ siteZip: '10001', siteCity: 'BROOKLYN' });
    component.onZipBlur();
    expect(component.cityOptions().map((o) => o.value)).toEqual(['EMPIRE STATE', 'NEW YORK']);
    expect(component.form.controls.siteState.value).toBe('NY');
    expect(component.errorOf('siteCity', 'City')).toBe('Select one of the cities of the zip code.');
    component.setCity('NEW YORK');
    expect(component.errorOf('siteCity', 'City')).toBeNull();
  });

  it('shows why a zip is unknown (legacy message 9002)', () => {
    api.lookupZip.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { zip: ['Enter a valid zip code.'] } } })),
    );
    render({ mode: 'create' });
    component.form.patchValue({ siteZip: '99999' });
    component.onZipBlur();
    expect(component.errorOf('siteZip', 'Zip Code')).toBe('Enter a valid zip code.');
  });

  it('a client change selects the client defaults and enables its fields (legacy mcmbCherwellClient_SelectedIndexChanged)', () => {
    render({ mode: 'create' });
    const controls = component.form.controls;
    component.setClient('6388');
    expect(api.clientCodes).toHaveBeenCalledWith('6388');
    expect(controls.statusCd.value).toBe('W');
    expect(controls.siteTypeCd.value).toBe('RET');
    expect(controls.caLocationCd.enabled).toBeTrue();
    expect(controls.incidentEmails.enabled).toBeTrue();
    expect(component.businessOptions().map((o) => o.label)).toEqual(['NONE', 'BANNER A']);
    controls.caLocationCd.setValue('4CF-001');
    component.setClient('NONE');
    expect(controls.caLocationCd.value).toBe('');
    expect(controls.caLocationCd.disabled).toBeTrue();
    expect(controls.statusCd.value).toBe('N');
  });

  it('saves a new site with the legacy normalisation', () => {
    render({ mode: 'create' });
    fill();
    component.setClient('6388');
    component.form.patchValue({ caLocationCd: '4cf-001 ', incidentEmails: 'a@b.com c@d.com,', nickname: 'front' });
    component.setSelect('siteBusinessId', '5');
    component.save();
    expect(api.create).toHaveBeenCalledWith(
      jasmine.objectContaining({
        siteName: 'ACME',
        siteAddr1: '1 MAIN ST',
        siteAddr2: null,
        siteCity: 'IRVINE',
        siteState: 'CA',
        siteZip: '926181234',
        siteCountry: 'US',
        sitePhoneNum: '(949) 555-1234',
        nickname: 'FRONT',
        statusCd: 'W',
        siteTypeCd: 'RET',
        siteBusinessId: 5,
        clientUid: '6388',
        caLocationCd: '4CF-001',
        incidentEmails: 'a@b.com, c@d.com',
        activeInd: 'Y',
        siteLockedInd: 'N',
      }),
    );
    expect(close).toHaveBeenCalledWith(jasmine.objectContaining({ kind: 'saved' }));
  });

  it('opens a site with its display values and saves it with the row version it read', () => {
    const element = render({ mode: 'edit', siteId: 645122 });
    expect(component.form.controls.siteZip.value).toBe('92618-1234');
    expect(component.form.controls.sitePhoneNum.value).toBe('(949) 555-1234');
    expect(element.textContent).toContain('10212 - Doe, John');
    expect(element.textContent).toContain('09/28/2026 10:13 AM');
    expect(element.querySelector('[data-testid="site-region"]')!.textContent!.trim()).toBe('WEST');
    component.form.controls.storeNum.setValue('1207');
    component.form.controls.storeNum.markAsDirty();
    component.save();
    expect(api.update).toHaveBeenCalledWith(645122, jasmine.objectContaining({ storeNum: '1207', rowVersion: 'AAAAAAAAB9E=', statusCd: 'N' }));
  });

  it('shows blank a stored status that is not in the client list, so it is chosen again', () => {
    api.get.and.returnValue(of(site({ statusCd: 'TC' })));
    render({ mode: 'edit', siteId: 645122 });
    component.save();
    expect(api.update).not.toHaveBeenCalled();
    expect(component.errorOf('statusCd', 'Site Status')).toBe('Site Status is required.');
    component.setSelect('statusCd', 'NEW');
    component.save();
    expect(api.update).toHaveBeenCalledWith(645122, jasmine.objectContaining({ statusCd: 'NEW' }));
  });

  it('keeps a locked site read-only without Edit Locked Sites', () => {
    api.get.and.returnValue(of(site({ siteLockedInd: 'Y' })));
    const element = render({ mode: 'edit', siteId: 645122 });
    expect(component.readOnly()).toBeTrue();
    expect(component.form.disabled).toBeTrue();
    expect(element.querySelector('[data-testid="site-save"]')).toBeNull();
    expect(element.querySelector('[data-testid="site-locked"]')!.textContent).toContain(LOCKED_READ_ONLY_MESSAGE);
  });

  it('lets Edit Locked Sites only unlock a locked site', () => {
    options = { editLockedSitesPermission: 'Update' };
    api.get.and.returnValue(of(site({ siteLockedInd: 'Y' })));
    const element = render({ mode: 'edit', siteId: 645122 });
    expect(component.lockedOnly()).toBeTrue();
    expect(component.form.controls.siteName.disabled).toBeTrue();
    expect(component.form.controls.siteLockedInd.enabled).toBeTrue();
    expect(element.querySelector('[data-testid="site-locked"]')!.textContent).toContain(LOCKED_UNLOCK_MESSAGE);
    component.form.controls.siteLockedInd.setValue('N');
    component.save();
    expect(api.update).toHaveBeenCalledWith(645122, jasmine.objectContaining({ siteLockedInd: 'N', siteName: 'BURLINGTON STORES' }));
  });

  it('shows the field errors of the API and a change made by another user', () => {
    render({ mode: 'edit', siteId: 645122 });
    api.update.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { siteName: ['Do not use the characters < or >.'] } } })),
    );
    component.save();
    expect(component.errorOf('siteName', 'Site Name')).toBe('Do not use the characters < or >.');
    api.update.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    component.form.controls.siteName.setValue('BURLINGTON');
    component.save();
    expect(component.conflict()).toBeTrue();
  });

  it('opens the contacts of the site, read-only in view mode', () => {
    render({ mode: 'edit', siteId: 645122 });
    component.openContacts();
    expect(openDialog.calls.mostRecent().args[0]).toBe(SiteContactsDialogComponent);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ siteId: 645122, siteName: 'BURLINGTON STORES', permission: 'Update' });
    TestBed.resetTestingModule();
    openDialog.calls.reset();
    render({ mode: 'view', siteId: 645122 });
    component.openContacts();
    expect(openDialog.calls.mostRecent().args[1].data.permission).toBe('View');
  });

  it('opens the comments and the history of the site, the comments read-only in view mode', () => {
    const element = render({ mode: 'edit', siteId: 645122 });
    expect(element.querySelector('[data-testid="site-open-comments"]')).not.toBeNull();
    expect(element.querySelector('[data-testid="site-open-history"]')).not.toBeNull();
    component.openComments();
    expect(openDialog.calls.mostRecent().args[0]).toBe(SiteCommentsDialogComponent);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ siteId: 645122, siteName: 'BURLINGTON STORES', permission: 'Update' });
    component.openHistory();
    expect(openDialog.calls.mostRecent().args[0]).toBe(SiteHistoryDialogComponent);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ siteId: 645122, siteName: 'BURLINGTON STORES' });
    TestBed.resetTestingModule();
    render({ mode: 'view', siteId: 645122 });
    component.openComments();
    expect(openDialog.calls.mostRecent().args[1].data.permission).toBe('View');
  });
});
