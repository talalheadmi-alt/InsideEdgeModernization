import { HttpClient, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { SessionLock } from '../auth/session-lock';
import { TokenStorage, createStoredSession } from '../auth/token-storage';
import { BROWSER_STORAGE, CLOCK } from '../config/browser';
import { FakeStorage, ImmediateLock, TEST_NOW, TestClock, makeAuthResponse } from '../../testing/auth-testing';
import { authInterceptor, needsAccessToken } from './auth.interceptor';

/** Lets pending promises (token lookup, refresh) settle. */
const tick = () => new Promise<void>((resolve) => setTimeout(resolve));

describe('authInterceptor', () => {
  let http: HttpTestingController;
  let client: HttpClient;
  let clock: TestClock;
  let auth: AuthService;
  let accessToken: string;

  beforeEach(async () => {
    clock = new TestClock();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: BROWSER_STORAGE, useValue: new FakeStorage() },
        { provide: CLOCK, useValue: clock.fn },
        { provide: SessionLock, useValue: new ImmediateLock() },
      ],
    });
    spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
    http = TestBed.inject(HttpTestingController);
    client = TestBed.inject(HttpClient);
    const session = createStoredSession(makeAuthResponse({ issuedAt: TEST_NOW }), TEST_NOW);
    accessToken = session.accessToken;
    TestBed.inject(TokenStorage).write(session);
    auth = TestBed.inject(AuthService);
    await auth.restoreSession();
  });

  afterEach(() => http.verify());

  it('knows which requests need a token', () => {
    expect(needsAccessToken('/api/countries?page=1', '/api')).toBeTrue();
    expect(needsAccessToken('/api/auth/change-password', '/api')).toBeTrue();
    expect(needsAccessToken('/api/auth/logout-all', '/api')).toBeTrue();
    expect(needsAccessToken('/api/auth/login', '/api')).toBeFalse();
    expect(needsAccessToken('/api/auth/refresh', '/api')).toBeFalse();
    expect(needsAccessToken('/api/auth/logout', '/api')).toBeFalse();
    expect(needsAccessToken('/api/auth/forgot-password', '/api')).toBeFalse();
    expect(needsAccessToken('/images/logo.svg', '/api')).toBeFalse();
    expect(needsAccessToken('/apiary', '/api')).toBeFalse();
  });

  it('adds the bearer token to API calls', async () => {
    const call = firstValueFrom(client.get('/api/countries'));
    await tick();
    const request = http.expectOne('/api/countries');
    expect(request.request.headers.get('Authorization')).toBe(`Bearer ${accessToken}`);
    request.flush({});
    await call;
  });

  it('sends anonymous auth calls without a token', async () => {
    const call = firstValueFrom(client.post('/api/auth/login', {}));
    const request = http.expectOne('/api/auth/login');
    expect(request.request.headers.has('Authorization')).toBeFalse();
    request.flush({});
    await call;
  });

  it('refreshes once for parallel 401s and retries each request once', async () => {
    const first = firstValueFrom(client.get('/api/a'));
    const second = firstValueFrom(client.get('/api/b'));
    await tick();

    http.expectOne('/api/a').flush(null, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/b').flush(null, { status: 401, statusText: 'Unauthorized' });
    await tick();

    const renewed = makeAuthResponse({ issuedAt: clock.now });
    http.expectOne('/api/auth/refresh').flush(renewed);
    await tick();

    const retryA = http.expectOne('/api/a');
    const retryB = http.expectOne('/api/b');
    expect(retryA.request.headers.get('Authorization')).toBe(`Bearer ${renewed.accessToken}`);
    expect(retryB.request.headers.get('Authorization')).toBe(`Bearer ${renewed.accessToken}`);
    retryA.flush({ ok: 'a' });
    retryB.flush({ ok: 'b' });

    expect(await first).toEqual({ ok: 'a' });
    expect(await second).toEqual({ ok: 'b' });
  });

  it('retries only once', async () => {
    const call = firstValueFrom(client.get('/api/a')).catch((error: HttpErrorResponse) => error);
    await tick();
    http.expectOne('/api/a').flush(null, { status: 401, statusText: 'Unauthorized' });
    await tick();
    http.expectOne('/api/auth/refresh').flush(makeAuthResponse({ issuedAt: clock.now }));
    await tick();
    http.expectOne('/api/a').flush(null, { status: 401, statusText: 'Unauthorized' });

    const error = await call;
    expect(error instanceof HttpErrorResponse && error.status).toBe(401);
    http.expectNone('/api/auth/refresh');
  });

  it('refreshes before sending when the access token is about to expire', async () => {
    clock.advance(14 * 60 * 1000 + 45_000);
    const call = firstValueFrom(client.get('/api/a'));
    await tick();

    const renewed = makeAuthResponse({ issuedAt: clock.now });
    http.expectOne('/api/auth/refresh').flush(renewed);
    await tick();

    const request = http.expectOne('/api/a');
    expect(request.request.headers.get('Authorization')).toBe(`Bearer ${renewed.accessToken}`);
    request.flush({});
    await call;
  });
});
