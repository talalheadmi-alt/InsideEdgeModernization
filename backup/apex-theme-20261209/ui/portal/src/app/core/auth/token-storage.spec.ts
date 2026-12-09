import { TestBed } from '@angular/core/testing';
import { BROWSER_STORAGE } from '../config/browser';
import { FakeStorage, TEST_NOW, makeAuthResponse, makeJwt } from '../../testing/auth-testing';
import {
  SESSION_STORAGE_KEY,
  TokenStorage,
  accessTokenExpiresAt,
  createStoredSession,
  decodeJwtPayload,
  isAccessTokenFresh,
  isRefreshTokenValid,
  refreshTokenExpiresAt,
} from './token-storage';

describe('token storage', () => {
  let storage: FakeStorage;
  let tokens: TokenStorage;

  beforeEach(() => {
    storage = new FakeStorage();
    TestBed.configureTestingModule({ providers: [{ provide: BROWSER_STORAGE, useValue: storage }] });
    tokens = TestBed.inject(TokenStorage);
  });

  it('decodes JWT payloads, including base64url characters', () => {
    const token = makeJwt({ sub: '1', name: 'Zoë ~ ?>', iat: 10, exp: 20 });
    expect(decodeJwtPayload(token)).toEqual({ sub: '1', name: 'Zoë ~ ?>', iat: 10, exp: 20 });
    expect(decodeJwtPayload('not-a-jwt')).toBeNull();
  });

  it('measures expiry from the time the tokens arrived, not from the server clock', () => {
    // The server clock is two hours ahead of the PC.
    const response = makeAuthResponse({ issuedAt: TEST_NOW + 2 * 60 * 60 * 1000 });
    const session = createStoredSession(response, TEST_NOW);

    expect(session.accessTokenLifetimeMs).toBe(15 * 60 * 1000);
    expect(session.refreshTokenLifetimeMs).toBe(10 * 60 * 60 * 1000);
    expect(accessTokenExpiresAt(session)).toBe(TEST_NOW + 15 * 60 * 1000);
    expect(refreshTokenExpiresAt(session)).toBe(TEST_NOW + 10 * 60 * 60 * 1000);
    expect(isAccessTokenFresh(session, TEST_NOW + 14 * 60 * 1000)).toBeTrue();
    expect(isAccessTokenFresh(session, TEST_NOW + 14 * 60 * 1000 + 31_000)).toBeFalse();
    expect(isRefreshTokenValid(session, TEST_NOW + 9 * 60 * 60 * 1000)).toBeTrue();
  });

  it('marks restricted tokens from the claim', () => {
    const session = createStoredSession(makeAuthResponse({ restricted: true }), TEST_NOW);
    expect(session.passwordChangeRequired).toBeTrue();
  });

  it('saves and loads the session', () => {
    const session = createStoredSession(makeAuthResponse(), TEST_NOW);
    tokens.write(session);

    expect(storage.getItem(SESSION_STORAGE_KEY)).not.toBeNull();
    expect(tokens.read(TEST_NOW + 1000)).toEqual(session);
  });

  it('removes corrupt data', () => {
    storage.setItem(SESSION_STORAGE_KEY, '{not json');
    expect(tokens.read(TEST_NOW)).toBeNull();
    expect(storage.getItem(SESSION_STORAGE_KEY)).toBeNull();

    storage.setItem(SESSION_STORAGE_KEY, JSON.stringify({ accessToken: 'x' }));
    expect(tokens.read(TEST_NOW)).toBeNull();
    expect(storage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('removes a session whose refresh token has expired', () => {
    tokens.write(createStoredSession(makeAuthResponse(), TEST_NOW));
    expect(tokens.read(TEST_NOW + 10 * 60 * 60 * 1000 + 1)).toBeNull();
    expect(storage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('clears the session', () => {
    tokens.write(createStoredSession(makeAuthResponse(), TEST_NOW));
    tokens.clear();
    expect(storage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });
});
