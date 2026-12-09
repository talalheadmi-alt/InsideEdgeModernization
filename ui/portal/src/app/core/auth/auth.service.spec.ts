import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { BROWSER_STORAGE, CLOCK } from '../config/browser';
import { FakeStorage, ImmediateLock, TEST_NOW, TestClock, makeAuthResponse } from '../../testing/auth-testing';
import { AuthService } from './auth.service';
import { SessionLock } from './session-lock';
import { SESSION_STORAGE_KEY, TokenStorage, createStoredSession } from './token-storage';

describe('AuthService', () => {
  let storage: FakeStorage;
  let clock: TestClock;
  let lock: ImmediateLock;
  let http: HttpTestingController;
  let router: Router;
  let navigate: jasmine.Spy;

  function create(): AuthService {
    return TestBed.inject(AuthService);
  }

  function saveSession(issuedAt = TEST_NOW, restricted = false) {
    const session = createStoredSession(makeAuthResponse({ issuedAt, restricted }), issuedAt);
    TestBed.inject(TokenStorage).write(session);
    return session;
  }

  beforeEach(() => {
    storage = new FakeStorage();
    clock = new TestClock();
    lock = new ImmediateLock();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: BROWSER_STORAGE, useValue: storage },
        { provide: CLOCK, useValue: clock.fn },
        { provide: SessionLock, useValue: lock },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    navigate = spyOn(router, 'navigate').and.resolveTo(true);
    spyOn(router, 'navigateByUrl').and.resolveTo(true);
  });

  afterEach(() => http.verify());

  it('saves the session after sign-in', async () => {
    const auth = create();
    const response = makeAuthResponse();
    response.password = { state: 'ExpiringSoon', kind: 'Regular', expiresAt: null, daysUntilExpiry: 5 };

    const result = firstValueFrom(auth.login({ mode: 'InsidEdge', userName: '12345', password: 'secret' }));
    const request = http.expectOne('/api/auth/login');
    expect(request.request.body).toEqual({ mode: 'InsidEdge', userName: '12345', password: 'secret' });
    request.flush(response);
    await result;

    expect(auth.status()).toBe('signedIn');
    expect(auth.user()?.displayName).toBe('John Doe');
    expect(auth.passwordInfo()?.daysUntilExpiry).toBe(5);
    expect(JSON.parse(storage.getItem(SESSION_STORAGE_KEY)!).refreshToken).toBe(response.refreshToken);
  });

  it('starts signed out without a saved session', async () => {
    const auth = create();
    await auth.restoreSession();
    expect(auth.status()).toBe('signedOut');
  });

  it('uses a saved session whose access token is still fresh', async () => {
    saveSession();
    clock.advance(5 * 60 * 1000);
    const auth = create();

    await auth.restoreSession();

    expect(auth.status()).toBe('signedIn');
    http.expectNone('/api/auth/refresh');
  });

  it('restores a restricted session as a pending password change', async () => {
    saveSession(TEST_NOW, true);
    const auth = create();
    await auth.restoreSession();
    expect(auth.status()).toBe('passwordChangeRequired');
  });

  it('refreshes at startup when the access token has expired', async () => {
    const saved = saveSession();
    clock.advance(60 * 60 * 1000);
    const auth = create();

    const restoring = auth.restoreSession();
    const request = http.expectOne('/api/auth/refresh');
    expect(request.request.body).toEqual({ refreshToken: saved.refreshToken });
    const renewed = makeAuthResponse({ issuedAt: clock.now });
    request.flush(renewed);
    await restoring;

    expect(auth.status()).toBe('signedIn');
    expect(auth.session()?.refreshToken).toBe(renewed.refreshToken);
    expect(JSON.parse(storage.getItem(SESSION_STORAGE_KEY)!).refreshToken).toBe(renewed.refreshToken);
  });

  it('keeps the saved session when the API cannot be reached at startup', async () => {
    saveSession();
    clock.advance(60 * 60 * 1000);
    const auth = create();

    const restoring = auth.restoreSession();
    http.expectOne('/api/auth/refresh').error(new ProgressEvent('error'), { status: 0 });
    await restoring;

    expect(auth.status()).toBe('signedIn');
    expect(storage.getItem(SESSION_STORAGE_KEY)).not.toBeNull();
  });

  it('runs one refresh for concurrent callers', async () => {
    saveSession();
    const auth = create();
    await auth.restoreSession();
    clock.advance(20 * 60 * 1000);

    const first = auth.refresh();
    const second = auth.refresh();
    http.expectOne('/api/auth/refresh').flush(makeAuthResponse({ issuedAt: clock.now }));
    const [a, b] = await Promise.all([first, second]);

    expect(a).toBe(b);
    expect(lock.calls).toBe(1);
  });

  it('adopts the tokens another tab refreshed while waiting for the lock', async () => {
    const saved = saveSession();
    const auth = create();
    await auth.restoreSession();
    clock.advance(20 * 60 * 1000);

    // Another tab refreshed and saved new tokens.
    const otherTab = createStoredSession(makeAuthResponse({ issuedAt: clock.now }), clock.now);
    TestBed.inject(TokenStorage).write(otherTab);

    const result = await auth.refresh(saved.refreshToken);

    http.expectNone('/api/auth/refresh');
    expect(result?.refreshToken).toBe(otherTab.refreshToken);
    expect(auth.session()?.accessToken).toBe(otherTab.accessToken);
  });

  it('ends the session when the refresh token is rejected', async () => {
    saveSession();
    const auth = create();
    await auth.restoreSession();
    clock.advance(20 * 60 * 1000);

    const refreshing = auth.refresh();
    http.expectOne('/api/auth/refresh').flush({ code: 'auth.invalid_refresh_token' }, { status: 401, statusText: 'Unauthorized' });
    const result = await refreshing;

    expect(result).toBeNull();
    expect(auth.status()).toBe('signedOut');
    expect(storage.getItem(SESSION_STORAGE_KEY)).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/signin'], jasmine.objectContaining({ queryParams: jasmine.objectContaining({ reason: 'session-ended' }) }));
  });

  it('signs out even when the logout call fails', async () => {
    const saved = saveSession();
    const auth = create();
    await auth.restoreSession();

    await auth.logout();
    const request = http.expectOne('/api/auth/logout');
    expect(request.request.body).toEqual({ refreshToken: saved.refreshToken });
    request.error(new ProgressEvent('error'), { status: 0 });

    expect(auth.status()).toBe('signedOut');
    expect(storage.getItem(SESSION_STORAGE_KEY)).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/signin']);
  });

  it('signs out everywhere and clears the session even when the API fails', async () => {
    saveSession();
    const auth = create();
    await auth.restoreSession();

    const done = auth.logoutEverywhere();
    http.expectOne('/api/auth/logout-all').flush(null, { status: 500, statusText: 'Server Error' });
    await done;

    expect(auth.status()).toBe('signedOut');
    expect(storage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('follows a sign-out made in another tab', async () => {
    saveSession();
    const auth = create();
    await auth.restoreSession();

    storage.removeItem(SESSION_STORAGE_KEY);
    auth.syncFromStorage();

    expect(auth.status()).toBe('signedOut');
    expect(navigate).toHaveBeenCalledWith(['/signin'], jasmine.objectContaining({ queryParams: jasmine.objectContaining({ reason: 'signed-out-elsewhere' }) }));
  });

  it('follows new tokens saved by another tab', async () => {
    saveSession();
    const auth = create();
    await auth.restoreSession();

    const otherTab = createStoredSession(makeAuthResponse(), clock.now);
    TestBed.inject(TokenStorage).write(otherTab);
    auth.syncFromStorage();

    expect(auth.session()?.refreshToken).toBe(otherTab.refreshToken);
    expect(auth.status()).toBe('signedIn');
  });

  it('saves the new tokens after a password change', async () => {
    saveSession(TEST_NOW, true);
    const auth = create();
    await auth.restoreSession();

    const changing = firstValueFrom(auth.changePassword({ currentPassword: 'a', newPassword: 'B', confirmNewPassword: 'B' }));
    const renewed = makeAuthResponse();
    http.expectOne('/api/auth/change-password').flush(renewed);
    await changing;

    expect(auth.status()).toBe('signedIn');
    expect(auth.session()?.refreshToken).toBe(renewed.refreshToken);
  });
});
