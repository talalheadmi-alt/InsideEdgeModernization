import { Injectable, inject } from '@angular/core';
import { BROWSER_STORAGE } from '../config/browser';
import { AuthResponse, AuthenticatedUser } from './auth.models';

/** localStorage key of the saved session. Removed on sign-out. */
export const SESSION_STORAGE_KEY = 'ie.session';

/** Refresh this long before the access token expires. */
export const ACCESS_TOKEN_REFRESH_MARGIN_MS = 30_000;

/** The session as saved in localStorage. */
export interface StoredSession {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
  refreshTokenExpiresAtUtc: string;
  user: AuthenticatedUser;
  /** Client clock (ms) when the tokens were received. Expiry is measured from here, so a wrong PC clock does not matter. */
  receivedAt: number;
  /** Access token lifetime in ms (JWT exp - iat). */
  accessTokenLifetimeMs: number;
  /** Refresh token lifetime in ms, measured on the server clock. */
  refreshTokenLifetimeMs: number;
  /** A restricted token that only allows change-password. */
  passwordChangeRequired: boolean;
}

/** Decodes the payload of a JWT without verifying it. Returns null for malformed tokens. */
export function decodeJwtPayload(token: string): Record<string, unknown> | null {
  const parts = token.split('.');
  if (parts.length !== 3) return null;
  try {
    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
    const padded = base64 + '='.repeat((4 - (base64.length % 4)) % 4);
    const json = decodeURIComponent(
      Array.from(atob(padded), (char) => '%' + char.charCodeAt(0).toString(16).padStart(2, '0')).join(''),
    );
    const payload: unknown = JSON.parse(json);
    return payload && typeof payload === 'object' ? (payload as Record<string, unknown>) : null;
  } catch {
    return null;
  }
}

/** Builds the saved session from a login, refresh or change-password response. */
export function createStoredSession(response: AuthResponse, now: number): StoredSession {
  const payload = decodeJwtPayload(response.accessToken);
  const accessExpiresAt = Date.parse(response.accessTokenExpiresAtUtc);
  const refreshExpiresAt = Date.parse(response.refreshTokenExpiresAtUtc);

  const exp = payload?.['exp'];
  const iat = payload?.['iat'];
  const accessTokenLifetimeMs =
    typeof exp === 'number' && typeof iat === 'number' && exp > iat
      ? (exp - iat) * 1000
      : Math.max(0, (Number.isFinite(accessExpiresAt) ? accessExpiresAt : now) - now);

  // Both tokens are issued at the same moment on the server, so the refresh lifetime is measured from there.
  const serverIssuedAt = Number.isFinite(accessExpiresAt) ? accessExpiresAt - accessTokenLifetimeMs : now;
  const refreshTokenLifetimeMs = Number.isFinite(refreshExpiresAt) ? Math.max(0, refreshExpiresAt - serverIssuedAt) : 0;

  return {
    accessToken: response.accessToken,
    accessTokenExpiresAtUtc: response.accessTokenExpiresAtUtc,
    refreshToken: response.refreshToken,
    refreshTokenExpiresAtUtc: response.refreshTokenExpiresAtUtc,
    user: response.user,
    receivedAt: now,
    accessTokenLifetimeMs,
    refreshTokenLifetimeMs,
    passwordChangeRequired: response.user.passwordChangeRequired || payload?.['ie_pwd_change'] === 'true',
  };
}

export function accessTokenExpiresAt(session: StoredSession): number {
  return session.receivedAt + session.accessTokenLifetimeMs;
}

export function refreshTokenExpiresAt(session: StoredSession): number {
  return session.receivedAt + session.refreshTokenLifetimeMs;
}

/** True while the access token has more than the refresh margin left. */
export function isAccessTokenFresh(session: StoredSession, now: number, marginMs = ACCESS_TOKEN_REFRESH_MARGIN_MS): boolean {
  return accessTokenExpiresAt(session) - marginMs > now;
}

export function isRefreshTokenValid(session: StoredSession, now: number): boolean {
  return refreshTokenExpiresAt(session) > now;
}

/** Reads, writes and clears the saved session. Corrupt or expired data is removed. */
@Injectable({ providedIn: 'root' })
export class TokenStorage {
  private readonly storage = inject(BROWSER_STORAGE);

  read(now: number): StoredSession | null {
    let raw: string | null = null;
    try {
      raw = this.storage?.getItem(SESSION_STORAGE_KEY) ?? null;
    } catch {
      return null;
    }
    if (!raw) return null;

    const session = parseSession(raw);
    if (!session || !isRefreshTokenValid(session, now)) {
      this.clear();
      return null;
    }
    return session;
  }

  write(session: StoredSession): void {
    try {
      this.storage?.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    } catch {
      // Storage full or blocked: the session still works for this tab.
    }
  }

  clear(): void {
    try {
      this.storage?.removeItem(SESSION_STORAGE_KEY);
    } catch {
      // Nothing to clear.
    }
  }
}

function parseSession(raw: string): StoredSession | null {
  let value: unknown;
  try {
    value = JSON.parse(raw);
  } catch {
    return null;
  }
  if (!value || typeof value !== 'object') return null;
  const session = value as Partial<StoredSession>;
  const user = session.user as Partial<AuthenticatedUser> | undefined;
  const valid =
    typeof session.accessToken === 'string' &&
    session.accessToken.length > 0 &&
    typeof session.refreshToken === 'string' &&
    session.refreshToken.length > 0 &&
    typeof session.accessTokenExpiresAtUtc === 'string' &&
    typeof session.refreshTokenExpiresAtUtc === 'string' &&
    typeof session.receivedAt === 'number' &&
    typeof session.accessTokenLifetimeMs === 'number' &&
    typeof session.refreshTokenLifetimeMs === 'number' &&
    typeof session.passwordChangeRequired === 'boolean' &&
    !!user &&
    typeof user.employeeId === 'number' &&
    typeof user.displayName === 'string';
  return valid ? (session as StoredSession) : null;
}
