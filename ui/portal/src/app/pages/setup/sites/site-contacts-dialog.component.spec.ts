import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject, of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { SiteContactFormDialogComponent } from './site-contact-form-dialog.component';
import { DELETE_CONTACT_MESSAGE, SiteContactsDialogComponent, SiteContactsDialogData } from './site-contacts-dialog.component';
import { SitesApiService } from './sites-api.service';
import { SiteContactSummary } from './sites.models';

const CONTACT: SiteContactSummary = {
  contactId: 110670,
  contactFirstName: 'JANE',
  contactLastName: 'DOE',
  titleDesc: 'STORE MANAGER',
  vndrUserId: '',
  contactTypeCd: 'S-P',
  contactTypeDesc: 'SITE PRIMARY',
  contactEmailAddr: 'jane@acme.com',
  activeInd: 'Y',
};

describe('SiteContactsDialogComponent', () => {
  let fixture: ComponentFixture<SiteContactsDialogComponent>;
  let component: SiteContactsDialogComponent;
  let api: jasmine.SpyObj<SitesApiService>;
  let openDialog: jasmine.Spy;
  let confirm: jasmine.Spy;
  let closed: Subject<unknown>;

  function render(data: SiteContactsDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [SiteContactsDialogComponent],
      providers: [
        { provide: SitesApiService, useValue: api },
        { provide: DialogRef, useValue: { close: jasmine.createSpy('close') } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(SiteContactsDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    closed = new Subject();
    api = jasmine.createSpyObj<SitesApiService>('SitesApiService', ['contacts', 'deleteContact']);
    api.contacts.and.returnValue(of([CONTACT, { ...CONTACT, contactId: 2, activeInd: 'N' }]));
    api.deleteContact.and.returnValue(of(undefined));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed, close: () => undefined }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
  });

  it('lists the contacts with the legacy Site Contact Summary columns (no external e-mail)', () => {
    const element = render({ siteId: 645124, siteName: 'TCS', permission: 'Update' });
    expect(api.contacts).toHaveBeenCalledWith(645124);
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toContain('Vendor User Id');
    expect(headers).toContain('Contact Type');
    expect(headers).not.toContain('External Email Address');
    expect(element.textContent).toContain('SITE PRIMARY');
    expect(component.title).toBe('Site Contacts of 645124 - TCS');
    expect(component.isActive({ ...CONTACT, activeInd: 'N' })).toBeFalse();
  });

  it('opens the contact form and reloads after a save', () => {
    render({ siteId: 645124, siteName: 'TCS', permission: 'Update' });
    component.create();
    expect(openDialog.calls.mostRecent().args[0]).toBe(SiteContactFormDialogComponent);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ mode: 'create', siteId: 645124, contactId: undefined });
    closed.next({ kind: 'saved' });
    expect(api.contacts).toHaveBeenCalledTimes(2);
    component.onAction('open', CONTACT);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ mode: 'edit', siteId: 645124, contactId: 110670 });
  });

  it('deletes a contact after the legacy confirmation and shows why a contact in use stays', () => {
    render({ siteId: 645124, siteName: 'TCS', permission: 'Update' });
    component.onAction('delete', CONTACT);
    expect(confirm.calls.mostRecent().args[0].message).toBe(DELETE_CONTACT_MESSAGE);
    expect(api.deleteContact).toHaveBeenCalledWith(645124, 110670);
    api.deleteContact.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'site_contact.in_use', detail: 'The contact is used by other records and cannot be deleted.' } })),
    );
    component.onAction('delete', CONTACT);
    expect(component.error()).toBe('The contact is used by other records and cannot be deleted.');
  });

  it('is read-only with View (or for a locked site)', () => {
    const element = render({ siteId: 645124, siteName: 'TCS', permission: 'View' });
    expect(element.querySelector('[data-testid="site-contacts-add"]')).toBeNull();
    expect(component.actionsFor().map((a) => a.label)).toEqual(['View']);
    component.onAction('delete', CONTACT);
    expect(api.deleteContact).not.toHaveBeenCalled();
    component.onAction('open', CONTACT);
    expect(openDialog.calls.mostRecent().args[1].data.mode).toBe('view');
  });
});
