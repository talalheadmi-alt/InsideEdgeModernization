import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject, of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { VendorContactFormDialogComponent } from './vendor-contact-form-dialog.component';
import { VendorContactsDialogComponent, VendorContactsDialogData } from './vendor-contacts-dialog.component';
import { VendorsApiService } from './vendors-api.service';
import { VendorContactSummary } from './vendors.models';

const CONTACT: VendorContactSummary = {
  contactId: 100,
  contactFirstName: 'JANE',
  contactLastName: 'DOE',
  titleDesc: 'BUYER',
  contactTypeCd: 'V-P',
  contactTypeDesc: 'VENDOR PRIMARY',
  contactEmailAddr: 'jane@acme.com',
  primaryPhone: '9495551234',
  activeInd: 'Y',
};

describe('VendorContactsDialogComponent', () => {
  let fixture: ComponentFixture<VendorContactsDialogComponent>;
  let component: VendorContactsDialogComponent;
  let api: jasmine.SpyObj<VendorsApiService>;
  let openDialog: jasmine.Spy;
  let closed: Subject<unknown>;

  function render(data: VendorContactsDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [VendorContactsDialogComponent],
      providers: [
        { provide: VendorsApiService, useValue: api },
        { provide: DialogRef, useValue: { close: jasmine.createSpy('close') } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(VendorContactsDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    closed = new Subject();
    api = jasmine.createSpyObj<VendorsApiService>('VendorsApiService', ['contacts', 'deleteContact']);
    api.contacts.and.returnValue(of([CONTACT]));
    api.deleteContact.and.returnValue(of(undefined));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed, close: () => undefined }));
  });

  it('lists the contacts with the legacy summary columns', () => {
    const element = render({ vndrId: 5, vndrName: 'ACME', permission: 'Update' });
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toContain('Vendor User Id');
    expect(headers).toContain('External Email Address');
    expect(element.textContent).toContain('VENDOR PRIMARY');
  });

  it('opens the contact form and reloads after a save', () => {
    render({ vndrId: 5, vndrName: 'ACME', permission: 'Update' });
    component.create();
    expect(openDialog.calls.mostRecent().args[0]).toBe(VendorContactFormDialogComponent);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ mode: 'create', vndrId: 5, contactId: undefined });
    closed.next({ kind: 'saved' });
    expect(api.contacts).toHaveBeenCalledTimes(2);
  });

  it('deletes a contact after the confirmation and shows why a contact on a purchase order stays', () => {
    render({ vndrId: 5, vndrName: 'ACME', permission: 'Update' });
    component.onAction('delete', CONTACT);
    expect(api.deleteContact).toHaveBeenCalledWith(5, 100);
    api.deleteContact.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'vendor_contact.in_use', detail: 'This contact is used on a purchase order and cannot be deleted.' } })),
    );
    component.onAction('delete', CONTACT);
    expect(component.error()).toBe('This contact is used on a purchase order and cannot be deleted.');
  });

  it('only views contacts with the View permission', () => {
    const element = render({ vndrId: 5, vndrName: 'ACME', permission: 'View' });
    expect(element.querySelector('[data-testid="vendor-contacts-add"]')).toBeNull();
    expect(component.actionsFor().map((a) => a.id)).toEqual(['open']);
    component.onAction('open', CONTACT);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ mode: 'view', vndrId: 5, contactId: 100 });
  });
});
