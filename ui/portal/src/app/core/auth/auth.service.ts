import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, NgZone, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, firstValueFrom, tap } from 'rxjs';
import { BROWSER_STORAGE, CLOCK } from '../config/browser';
import { AuthApiService } from './auth-api.service';
import { AuthResponse, AuthStatus, ChangePasswordRequest, LoginRequest, PasswordInfo, SignInReason } from './auth.models';
import { SessionLock } from './session-lock';
import { SESSION_STORAGE_KEY, StoredSession, TokenStorage, createStoredSession, isAccessTokenFresh } from './token-storage';

const AUTH_PAGES = ['/signin', '/forgot-password', '/change-password'];

/** True for URLs of the sign-in pages, where a return URL makes no sense. */
export function isAuthPageUrl(url: string): boolean {
  const path = url.split(/[?#]/)[0];
  return AUTH_PAGES.some((page) => path === page || path.startsWith(page + '/'));
}

/** Accepts only in-app URLs (protects against open redirects). */
export function safeReturnUrl(value: string | null | undefined, fallback = '/'): string {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\') || isAuthPageUrl(value)) {
    return fallback;
  }
  return value;
}

/**
 * Owns the signed-in session: sign-in, saved-session restore, token refresh (one at a time, across tabs),
 * sign-out, and following sign-in or sign-out in other tabs.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(AuthApiService);
  private readonly tokens = inject(TokenStorage);
  private readonly lock = inject(SessionLock);
  private readonly router = inject(Router);
  private readonly zone = inject(NgZone);
  private readonly now = inject(CLOCK);
  private readonly storage = inject(BROWSER_STORAGE);

  private readonly sessionState = signal<StoredSession | null>(null);
  private readonly statusState = signal<AuthStatus>('unknown');
  private readonly passwordInfoState = signal<PasswordInfo | null>(null);
  private refreshInFlight: Promise<StoredSession | null> | null = null;

  readonly session = this.sessionState.asReadonly();
  readonly status = this.statusState.asReadonly();
  readonly user = computed(() => this.sessionState()?.user ?? null);
  readonly isSignedIn = computed(() => this.statusState() === 'signedIn');
  /** Password state returned by the last interactive sign-in (used for the expiry notice). */
  readonly passwordInfo = this.passwordInfoState.asReadonly();

  constructor() {
    if (typeof window !== 'undefined') {
      window.addEventListener('storage', (event: StorageEvent) => {
        if (event.key !== null && event.key !== SESSION_STORAGE_KEY) return;
        if (event.storageArea && this.storage && event.storageArea !== this.storage) return;
        this.zone.run(() => this.syncFromStorage());
      });
    }
  }

  /** Runs once at startup: uses the saved session, refreshing it when the access token has expired. */
  async restoreSession(): Promise<void> {
    const stored = this.tokens.read(this.now());
    if (!stored) {
      this.statusState.set('signedOut');
      return;
    }
    if (isAccessTokenFresh(stored, this.now())) {
      this.adopt(stored);
      return;
    }
    try {
      await this.refresh(stored.refreshToken);
    } catch {
      // The API could not be reached: keep the saved session; the next request tries again.
      this.adopt(stored);
    }
  }

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.api.login(request).pipe(
      tap((response) => {
        this.store(response);
        this.passwordInfoState.set(response.password);
      }),
    );
  }

  changePassword(request: ChangePasswordRequest): Observable<AuthResponse> {
    return this.api.changePassword(request).pipe(
      tap((response) => {
        this.store(response);
        this.passwordInfoState.set(null);
      }),
    );
  }

  /** Clears the expiry notice once it has been shown. */
  acknowledgePasswordInfo(): void {
    this.passwordInfoState.set(null);
  }

  /** A valid access token, refreshed first when it is about to expire. Null when signed out. */
  async getAccessToken(): Promise<string | null> {
    const session = this.sessionState();
    if (!session) return null;
    if (isAccessTokenFresh(session, this.now())) return session.accessToken;
    const refreshed = await this.refresh();
    return refreshed?.accessToken ?? null;
  }

  /** Called after a 401: refreshes unless another request already did. Null when the session has ended. */
  async recoverFromUnauthorized(failedAccessToken: string): Promise<StoredSession | null> {
    const current = this.sessionState();
    if (!current) return null;
    if (current.accessToken !== failedAccessToken && isAccessTokenFresh(current, this.now())) {
      return current;
    }
    return this.refresh();
  }

  /**
   * Refreshes the tokens. Only one refresh runs per tab, and the Web Lock keeps tabs from refreshing together.
   * Resolves null when the session has ended; rejects when the API could not be reached.
   */
  refresh(knownRefreshToken: string | null = this.sessionState()?.refreshToken ?? null): Promise<StoredSession | null> {
    if (!this.refreshInFlight) {
      this.refreshInFlight = this.lock
        .run(() => this.refreshWithLock(knownRefreshToken))
        .finally(() => (this.refreshInFlight = null));
    }
    return this.refreshInFlight;
  }

  /** Signs out: ends the login on the server (errors ignored) and removes the saved session. */
  async logout(): Promise<void> {
    const session = this.sessionState() ?? this.tokens.read(this.now());
    if (session) {
      this.api.logout(session.refreshToken).subscribe({ error: () => undefined });
    }
    this.tokens.clear();
    this.setSignedOut();
    await this.router.navigate(['/signin']);
  }

  /** Ends every login of the user (all browsers), then signs out here. */
  async logoutEverywhere(): Promise<void> {
    try {
      await firstValueFrom(this.api.logoutAll());
    } catch {
      // Sign out here even if the server could not be reached.
    }
    this.tokens.clear();
    this.setSignedOut();
    await this.router.navigate(['/signin']);
  }

  /** Ends the session without calling the API (token rejected) and opens the sign-in page. */
  endSession(reason: SignInReason = 'session-ended'): void {
    const wasSignedIn = this.statusState() === 'signedIn' || this.statusState() === 'passwordChangeRequired';
    this.tokens.clear();
    this.setSignedOut();
    if (wasSignedIn) this.navigateToSignIn(reason);
  }

  /** Applies a change made by another tab (sign-in, refresh or sign-out). */
  syncFromStorage(): void {
    const stored = this.tokens.read(this.now());
    const previousStatus = this.statusState();
    const previousUser = this.sessionState()?.user.employeeId;

    if (!stored) {
      if (previousStatus === 'signedIn' || previousStatus === 'passwordChangeRequired') {
        this.setSignedOut();
        this.navigateToSignIn('signed-out-elsewhere');
      }
      return;
    }

    this.adopt(stored);
    if (previousStatus === 'signedOut' || (previousUser !== undefined && previousUser !== stored.user.employeeId)) {
      void this.router.navigateByUrl(stored.passwordChangeRequired ? '/change-password' : '/');
    }
  }

  private async refreshWithLock(knownRefreshToken: string | null): Promise<StoredSession | null> {
    const now = this.now();
    const stored = this.tokens.read(now);
    if (!stored) {
      this.endSession('session-ended');
      return null;
    }

    // Another tab refreshed while this one waited for the lock: use its tokens.
    if (knownRefreshToken !== null && stored.refreshToken !== knownRefreshToken && isAccessTokenFresh(stored, now)) {
      this.adopt(stored);
      return stored;
    }

    try {
      const response = await firstValueFrom(this.api.refresh(stored.refreshToken));
      return this.store(response);
    } catch (error) {
      if (error instanceof HttpErrorResponse && (error.status === 400 || error.status === 401)) {
        this.endSession('session-ended');
        return null;
      }
      throw error;
    }
  }

  private store(response: AuthResponse): StoredSession {
    const session = createStoredSession(response, this.now());
    this.tokens.write(session);
    this.adopt(session);
    return session;
  }

  private adopt(session: StoredSession): void {
    this.sessionState.set(session);
    this.statusState.set(session.passwordChangeRequired ? 'passwordChangeRequired' : 'signedIn');
  }

  private setSignedOut(): void {
    this.sessionState.set(null);
    this.passwordInfoState.set(null);
    this.statusState.set('signedOut');
  }

  private navigateToSignIn(reason: SignInReason): void {
    const current = this.router.url;
    const returnUrl = current && current !== '/' && !isAuthPageUrl(current) ? current : undefined;
    void this.router.navigate(['/signin'], { queryParams: { returnUrl, reason } });
  }
}
