import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { AuthStatus } from './auth.models';
import { AuthService } from './auth.service';
import { authGuard } from './auth.guards';

describe('authGuard', () => {
  const status = signal<AuthStatus>('signedOut');
  let router: Router;

  beforeEach(() => {
    status.set('signedOut');
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { status } },
      ],
    });
    router = TestBed.inject(Router);
  });

  function runGuard(url: string): boolean | UrlTree {
    return TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot),
    ) as boolean | UrlTree;
  }

  it('sends signed-out visitors to the landing page', () => {
    expect(router.serializeUrl(runGuard('/') as UrlTree)).toBe('/welcome');
  });

  it('preserves a protected deep link for the sign-in journey', () => {
    expect(router.serializeUrl(runGuard('/setup/vendors') as UrlTree)).toBe('/welcome?returnUrl=%2Fsetup%2Fvendors');
  });

  it('allows signed-in visitors into the portal', () => {
    status.set('signedIn');

    expect(runGuard('/')).toBeTrue();
  });
});
