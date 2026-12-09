import { AuthResponse, AuthenticatedUser } from '../core/auth/auth.models';
import { SessionLock } from '../core/auth/session-lock';

/** Test-only helpers for the auth layer. */

export const TEST_NOW = Date.UTC(2026, 11, 8, 9, 0, 0);

function base64Url(value: string): string {
  // UTF-8 encode first, as JWT libraries do.
  const bytes = new TextEncoder().encode(value);
  const binary = Array.from(bytes, (byte) => String.fromCharCode(byte)).join('');
  return btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

/** An unsigned JWT with the given payload (the client never verifies signatures). */
export function makeJwt(payload: Record<string, unknown>): string {
  return `${base64Url(JSON.stringify({ alg: 'HS256', typ: 'JWT' }))}.${base64Url(JSON.stringify(payload))}.signature`;
}

export function makeUser(overrides: Partial<AuthenticatedUser> = {}): AuthenticatedUser {
  return {
    employeeId: 12345,
    fullName: 'Doe, John',
    displayName: 'John Doe',
    email: 'jdoe@acuative.com',
    departmentId: 'IT',
    authenticationMode: 'InsidEdge',
    passwordChangeRequired: false,
    ...overrides,
  };
}

let tokenCounter = 0;

/** A login/refresh response issued at `issuedAt` (server clock) with 15-minute and 10-hour lifetimes. */
export function makeAuthResponse(
  options: { issuedAt?: number; user?: Partial<AuthenticatedUser>; restricted?: boolean; accessMinutes?: number } = {},
): AuthResponse {
  const issuedAt = options.issuedAt ?? TEST_NOW;
  const accessMinutes = options.accessMinutes ?? 15;
  const iat = Math.floor(issuedAt / 1000);
  const exp = iat + accessMinutes * 60;
  tokenCounter++;
  const payload: Record<string, unknown> = { sub: '12345', name: 'John Doe', iat, exp, jti: `jti-${tokenCounter}` };
  if (options.restricted) payload['ie_pwd_change'] = 'true';
  return {
    accessToken: makeJwt(payload),
    accessTokenExpiresAtUtc: new Date(exp * 1000).toISOString(),
    refreshToken: `refresh-${tokenCounter}`,
    refreshTokenExpiresAtUtc: new Date(issuedAt + 10 * 60 * 60 * 1000).toISOString(),
    user: makeUser({ passwordChangeRequired: !!options.restricted, ...options.user }),
    password: null,
  };
}

/** In-memory Storage. */
export class FakeStorage implements Storage {
  private readonly items = new Map<string, string>();

  get length(): number {
    return this.items.size;
  }

  clear(): void {
    this.items.clear();
  }

  getItem(key: string): string | null {
    return this.items.has(key) ? this.items.get(key)! : null;
  }

  key(index: number): string | null {
    return Array.from(this.items.keys())[index] ?? null;
  }

  removeItem(key: string): void {
    this.items.delete(key);
  }

  setItem(key: string, value: string): void {
    this.items.set(key, String(value));
  }
}

/** Runs work immediately; counts the calls. */
export class ImmediateLock extends SessionLock {
  calls = 0;

  run<T>(work: () => Promise<T>): Promise<T> {
    this.calls++;
    return work();
  }
}

/** A mutable clock for tests. */
export class TestClock {
  now = TEST_NOW;

  readonly fn = (): number => this.now;

  advance(ms: number): void {
    this.now += ms;
  }
}
