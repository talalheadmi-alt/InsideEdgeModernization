import { HttpErrorResponse } from '@angular/common/http';
import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { BROWSER_STORAGE } from '../../../core/config/browser';
import { ToastService } from '../../../core/services/toast.service';
import { FakeStorage, makeAuthResponse } from '../../../testing/auth-testing';
import { LOGIN_MODE_STORAGE_KEY, SignInComponent, passwordExpiryMessage } from './sign-in.component';

@Component({ template: 'target' })
class TargetComponent {}

describe('passwordExpiryMessage', () => {
  it('counts the days left', () => {
    expect(passwordExpiryMessage(0)).toBe('Your password expires today.');
    expect(passwordExpiryMessage(1)).toBe('Your password expires tomorrow.');
    expect(passwordExpiryMessage(5)).toBe('Your password expires in 5 days.');
  });
});

describe('SignInComponent', () => {
  let storage: FakeStorage;
  let login: jasmine.Spy;
  let acknowledgePasswordInfo: jasmine.Spy;

  async function open(url = '/signin'): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement };
  }

  function type(element: HTMLElement, id: string, value: string): void {
    const input = element.querySelector<HTMLInputElement>(`#${id}`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  function submit(harness: RouterTestingHarness, element: HTMLElement): void {
    element.querySelector<HTMLButtonElement>('[data-testid="sign-in-submit"]')!.click();
    harness.detectChanges();
  }

  beforeEach(() => {
    storage = new FakeStorage();
    login = jasmine.createSpy('login').and.returnValue(of(makeAuthResponse()));
    acknowledgePasswordInfo = jasmine.createSpy('acknowledgePasswordInfo');
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'signin', component: SignInComponent },
          { path: 'change-password', component: TargetComponent },
          { path: 'setup/countries', component: TargetComponent },
          { path: 'profile', component: TargetComponent },
          { path: '', component: TargetComponent },
        ]),
        { provide: BROWSER_STORAGE, useValue: storage },
        { provide: AuthService, useValue: { login, acknowledgePasswordInfo, status: signal('signedOut'), user: signal(null) } },
      ],
    });
  });

  it('switches between the InsidEdge and Windows modes and remembers the choice', async () => {
    const { harness, element } = await open();
    expect(element.querySelector('label[for="userName"]')!.textContent).toContain('Employee ID');

    element.querySelector<HTMLButtonElement>('[data-mode="Windows"]')!.click();
    harness.detectChanges();

    expect(element.querySelector('label[for="userName"]')!.textContent).toContain('Windows user name');
    expect(storage.getItem(LOGIN_MODE_STORAGE_KEY)).toBe('Windows');
  });

  it('does not submit a non-numeric employee ID', async () => {
    const { harness, element } = await open();
    type(element, 'userName', 'jdoe');
    type(element, 'password', 'secret');
    submit(harness, element);

    expect(login).not.toHaveBeenCalled();
    expect(element.textContent).toContain('digits only');
  });

  it('signs in and opens the return URL', async () => {
    const { harness, element } = await open('/signin?returnUrl=%2Fsetup%2Fcountries');
    type(element, 'userName', ' 12345 ');
    type(element, 'password', 'secret');
    submit(harness, element);
    await harness.fixture.whenStable();

    expect(login).toHaveBeenCalledWith({ mode: 'InsidEdge', userName: '12345', password: 'secret' });
    expect(TestBed.inject(Router).url).toBe('/setup/countries');
  });

  it('opens the forced change page for a temporary password', async () => {
    login.and.returnValue(of(makeAuthResponse({ restricted: true })));
    const { harness, element } = await open();
    type(element, 'userName', '12345');
    type(element, 'password', 'Temp#1234');
    submit(harness, element);
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/change-password');
  });

  it('shows the API message for wrong credentials', async () => {
    login.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 401, error: { code: 'auth.invalid_credentials', detail: 'The user name or password is incorrect.' } })),
    );
    const { harness, element } = await open();
    type(element, 'userName', '12345');
    type(element, 'password', 'wrong');
    submit(harness, element);

    expect(element.querySelector('[data-testid="sign-in-error"]')!.textContent).toContain('The user name or password is incorrect.');
  });

  it('offers a temporary password when the password has expired', async () => {
    login.and.returnValue(throwError(() => new HttpErrorResponse({ status: 403, error: { code: 'auth.password_expired' } })));
    const { harness, element } = await open();
    type(element, 'userName', '12345');
    type(element, 'password', 'old');
    submit(harness, element);

    const alert = element.querySelector('[data-testid="sign-in-error"]')!;
    expect(alert.textContent).toContain('expired');
    expect(alert.querySelector('a[href="/forgot-password"]')).not.toBeNull();
  });

  it('explains the rate limit', async () => {
    login.and.returnValue(throwError(() => new HttpErrorResponse({ status: 429, error: null })));
    const { harness, element } = await open();
    type(element, 'userName', '12345');
    type(element, 'password', 'x');
    submit(harness, element);

    expect(element.textContent).toContain('Too many attempts');
  });

  it('warns when the password expires soon and links to the change-password dialog', async () => {
    const response = makeAuthResponse();
    response.password = { state: 'ExpiringSoon', kind: 'Regular', expiresAt: '2026-12-13T00:00:00', daysUntilExpiry: 5 };
    login.and.returnValue(of(response));
    const warning = spyOn(TestBed.inject(ToastService), 'warning').and.returnValue(1);
    const { harness, element } = await open();
    type(element, 'userName', '12345');
    type(element, 'password', 'secret');
    submit(harness, element);
    await harness.fixture.whenStable();

    expect(acknowledgePasswordInfo).toHaveBeenCalled();
    expect(warning).toHaveBeenCalledWith('Your password expires in 5 days.', jasmine.objectContaining({ action: jasmine.objectContaining({ label: 'Change now' }) }));

    warning.calls.mostRecent().args[1]!.action!.onClick();
    await harness.fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/profile?changePassword=1');
  });

  it('does not warn when the password is fine', async () => {
    const warning = spyOn(TestBed.inject(ToastService), 'warning').and.returnValue(1);
    const { harness, element } = await open();
    type(element, 'userName', '12345');
    type(element, 'password', 'secret');
    submit(harness, element);
    await harness.fixture.whenStable();

    expect(warning).not.toHaveBeenCalled();
  });

  it('says why the sign-in page opened', async () => {
    const { element } = await open('/signin?reason=session-ended');
    expect(element.textContent).toContain('Your session has ended');
  });
});
