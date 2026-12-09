import { Injectable } from '@angular/core';

/** Lock name shared by every tab of the portal. */
export const SESSION_LOCK_NAME = 'ie-session-refresh';

/**
 * Runs token refreshes one at a time across tabs. A rotated refresh token cannot be used twice,
 * so two tabs refreshing with the same token would end the whole login.
 */
@Injectable({ providedIn: 'root', useFactory: () => new WebLocksSessionLock() })
export abstract class SessionLock {
  abstract run<T>(work: () => Promise<T>): Promise<T>;
}

/** Uses the Web Locks API; runs the work without a cross-tab lock where the API is missing. */
export class WebLocksSessionLock extends SessionLock {
  run<T>(work: () => Promise<T>): Promise<T> {
    const locks = typeof navigator === 'undefined' ? undefined : navigator.locks;
    if (!locks || typeof locks.request !== 'function') {
      return work();
    }
    return locks.request(SESSION_LOCK_NAME, () => work()) as Promise<T>;
  }
}
