import { HttpContext, HttpContextToken } from '@angular/common/http';

/** Set on a request when the caller shows its own error message instead of the global toast. */
export const SKIP_ERROR_TOAST = new HttpContextToken<boolean>(() => false);

/** Marks a request that was already retried after a token refresh, so it is never retried twice. */
export const AUTH_RETRIED = new HttpContextToken<boolean>(() => false);

/** Context for requests whose errors are handled by the page. */
export function handledErrors(context: HttpContext = new HttpContext()): HttpContext {
  return context.set(SKIP_ERROR_TOAST, true);
}

/** Set on a background request (token refresh, polling) so the top loading bar ignores it. */
export const SKIP_LOADING_BAR = new HttpContextToken<boolean>(() => false);

/** Context for background requests that should not show the top loading bar. */
export function backgroundRequest(context: HttpContext = new HttpContext()): HttpContext {
  return context.set(SKIP_LOADING_BAR, true);
}
