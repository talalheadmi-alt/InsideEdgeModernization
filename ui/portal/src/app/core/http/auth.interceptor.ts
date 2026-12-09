import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { API_BASE_URL } from '../config/api.config';
import { AUTH_RETRIED } from './http-context';

/** Auth endpoints that take no access token. change-password and logout-all do take one. */
const ANONYMOUS_PATHS = ['/auth/login', '/auth/refresh', '/auth/logout', '/auth/forgot-password'];

/** True when the request goes to the API and needs a bearer token. */
export function needsAccessToken(url: string, baseUrl: string): boolean {
  const path = url.split(/[?#]/)[0];
  if (path !== baseUrl && !path.startsWith(baseUrl + '/')) return false;
  const relative = path.substring(baseUrl.length);
  return !ANONYMOUS_PATHS.includes(relative);
}

function withToken<T>(request: HttpRequest<T>, token: string | null): HttpRequest<T> {
  return token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;
}

/**
 * Adds the bearer token to API calls, refreshing it first when it is about to expire.
 * On a 401 it refreshes once and retries the request once.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const baseUrl = inject(API_BASE_URL);
  if (!needsAccessToken(request.url, baseUrl)) {
    return next(request);
  }
  const auth = inject(AuthService);

  return from(auth.getAccessToken()).pipe(
    switchMap((token) =>
      next(withToken(request, token)).pipe(
        catchError((error: unknown) => {
          if (
            !token ||
            !(error instanceof HttpErrorResponse) ||
            error.status !== 401 ||
            request.context.get(AUTH_RETRIED)
          ) {
            return throwError(() => error);
          }
          return from(auth.recoverFromUnauthorized(token)).pipe(
            switchMap((session) => {
              if (!session) return throwError(() => error);
              request.context.set(AUTH_RETRIED, true);
              return next(withToken(request, session.accessToken));
            }),
          );
        }),
      ),
    ),
  );
};
