import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

/** Portal pages: signed-in users only. A pending password change must be done first. */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  switch (auth.status()) {
    case 'signedIn':
      return true;
    case 'passwordChangeRequired':
      return router.createUrlTree(['/change-password'], { queryParams: { returnUrl: state.url } });
    default:
      return router.createUrlTree(['/welcome'], {
        queryParams: { returnUrl: state.url === '/' ? undefined : state.url },
      });
  }
};

/** Sign-in and forgot-password: signed-out users only. */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  switch (auth.status()) {
    case 'signedIn':
      return router.createUrlTree(['/']);
    case 'passwordChangeRequired':
      return router.createUrlTree(['/change-password']);
    default:
      return true;
  }
};

/** Forced change-password page: only for sessions that must change the password. */
export const passwordChangeGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  switch (auth.status()) {
    case 'passwordChangeRequired':
      return true;
    case 'signedIn':
      return router.createUrlTree(['/']);
    default:
      return router.createUrlTree(['/signin']);
  }
};
