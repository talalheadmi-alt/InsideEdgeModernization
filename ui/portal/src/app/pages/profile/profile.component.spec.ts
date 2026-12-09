import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmDialogService } from '../../core/services/confirm-dialog.service';
import { DialogService } from '../../core/services/dialog.service';
import { ToastService } from '../../core/services/toast.service';
import { makePhone, makeProfile } from '../../testing/profile-testing';
import { EditPhonesDialogComponent, EditPhonesDialogData } from './personal-information/edit-phones-dialog.component';
import { ProfileApiService } from './profile-api.service';
import { ProfileComponent } from './profile.component';
import { ChangePasswordDialogComponent } from './security/change-password-dialog.component';

describe('ProfileComponent', () => {
  let get: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let confirm: jasmine.Spy;
  let logoutEverywhere: jasmine.Spy;
  let dialogClosed: Subject<unknown>;

  async function render(url = '/profile'): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement };
  }

  function click(harness: RouterTestingHarness, element: HTMLElement, testId: string): void {
    element.querySelector<HTMLElement>(`[data-testid="${testId}"]`)!.click();
    harness.detectChanges();
  }

  beforeEach(() => {
    get = jasmine.createSpy('get').and.returnValue(of(makeProfile()));
    dialogClosed = new Subject();
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: dialogClosed, close: () => undefined }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    logoutEverywhere = jasmine.createSpy('logoutEverywhere').and.resolveTo(undefined);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'profile', component: ProfileComponent }]),
        { provide: ProfileApiService, useValue: { get } },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: AuthService, useValue: { logoutEverywhere } },
      ],
    });
  });

  it('shows the employee details, phones and address from the API', async () => {
    const { element } = await render();
    const text = element.textContent!;

    expect(element.querySelector('[data-testid="profile-name"]')!.textContent).toContain('John Doe');
    expect(element.querySelector('[data-testid="profile-initials"]')!.textContent!.trim()).toBe('JD');
    expect(element.querySelector('img')).toBeNull();
    expect(element.querySelector('[data-testid="info-title"]')!.textContent).toContain('MGR - Manager');
    expect(element.querySelector('[data-testid="info-department"]')!.textContent).toContain('IT0001 - Information Technology');
    expect(element.querySelector('[data-testid="info-lan-id"]')!.textContent).toContain('TELSOURCE\\jdoe');
    expect(element.querySelector('[data-testid="info-sign-in-mode"]')!.textContent).toContain('InsidEdge ID');
    expect(element.querySelector('[data-testid="info-previous-sign-in"]')!.textContent).toContain('Dec 07, 2026');
    expect(element.querySelector('[data-testid="info-previous-sign-in"]')!.textContent).toContain('from 10.0.0.5');
    expect(element.querySelector('[data-testid="phone-list"]')!.textContent).toContain('555-0199 ext. 12');
    expect(text).toContain('Mobile');
    expect(element.querySelector('[data-testid="address-line1"]')!.textContent).toContain('100 Main St');
    expect(element.querySelector('[data-testid="address-line2"]')!.textContent).toContain('—');
    expect(text).toContain('Read-only');
    expect(text).not.toContain('Two-factor');
    expect(element.querySelector('[data-testid="edit-phones"]')).not.toBeNull();
  });

  it('hides Edit phones when the employee has no phone numbers', async () => {
    get.and.returnValue(of(makeProfile({ phones: [] })));
    const { element } = await render();

    expect(element.querySelector('[data-testid="edit-phones"]')).toBeNull();
    expect(element.querySelector('[data-testid="no-phones"]')).not.toBeNull();
  });

  it('shows an error with a retry when the profile cannot be loaded', async () => {
    get.and.returnValues(throwError(() => new HttpErrorResponse({ status: 503, error: { detail: 'The database is not available right now.' } })), of(makeProfile()));
    const { harness, element } = await render();

    expect(element.querySelector('[data-testid="profile-error"]')!.textContent).toContain('The database is not available right now.');
    // The cards that do not need the profile stay usable.
    expect(element.querySelector('[data-testid="change-password"]')).not.toBeNull();

    element.querySelector<HTMLButtonElement>('[data-testid="profile-error"] button')!.click();
    harness.detectChanges();

    expect(get).toHaveBeenCalledTimes(2);
    expect(element.querySelector('[data-testid="profile-name"]')!.textContent).toContain('John Doe');
  });

  it('shows the phones saved in the edit dialog, and the values it reloaded', async () => {
    const { harness, element } = await render();
    click(harness, element, 'edit-phones');

    expect(openDialog).toHaveBeenCalledWith(EditPhonesDialogComponent, jasmine.objectContaining({ ariaLabel: 'Edit phone numbers' }));
    const data = openDialog.calls.mostRecent().args[1].data as EditPhonesDialogData;
    expect(data.phones.length).toBe(2);

    data.reloaded!(makeProfile({ phones: [makePhone({ number: '555-7777' })] }));
    harness.detectChanges();
    expect(element.querySelector('[data-testid="phone-list"]')!.textContent).toContain('555-7777');

    dialogClosed.next(makeProfile({ phones: [makePhone({ number: '555-0000' })] }));
    harness.detectChanges();
    expect(element.querySelector('[data-testid="phone-list"]')!.textContent).toContain('555-0000');
  });

  it('keeps the card when the edit dialog is cancelled', async () => {
    const { harness, element } = await render();
    click(harness, element, 'edit-phones');
    dialogClosed.next(undefined);
    harness.detectChanges();

    expect(element.querySelector('[data-testid="phone-list"]')!.textContent).toContain('555-0100');
  });

  it('opens the change-password dialog from the Security card', async () => {
    const success = spyOn(TestBed.inject(ToastService), 'success').and.returnValue(1);
    const { harness, element } = await render();
    click(harness, element, 'change-password');

    expect(openDialog).toHaveBeenCalledWith(ChangePasswordDialogComponent, jasmine.objectContaining({ ariaLabel: 'Change password' }));
    dialogClosed.next(true);
    expect(success).toHaveBeenCalledWith('Your password was changed.');
  });

  it('opens the change-password dialog for ?changePassword=1 and removes the parameter', async () => {
    const { harness } = await render('/profile?changePassword=1');
    await harness.fixture.whenStable();

    expect(openDialog).toHaveBeenCalledOnceWith(ChangePasswordDialogComponent, jasmine.anything());
    expect(TestBed.inject(Router).url).toBe('/profile');
  });

  it('signs out of all devices after confirmation', async () => {
    const { harness, element } = await render();
    click(harness, element, 'sign-out-everywhere');

    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ tone: 'danger', confirmLabel: 'Sign out everywhere' }));
    expect(logoutEverywhere).toHaveBeenCalled();
  });

  it('does not sign out when the confirmation is cancelled', async () => {
    confirm.and.returnValue(of(false));
    const { harness, element } = await render();
    click(harness, element, 'sign-out-everywhere');

    expect(logoutEverywhere).not.toHaveBeenCalled();
  });
});
