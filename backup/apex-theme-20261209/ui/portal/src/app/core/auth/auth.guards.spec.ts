import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { AuthStatus } from './auth.models';
import { authGuard, guestGuard, passwordChangeGuard } from './auth.guards';
import { AuthService } from './auth.service';

describe('auth guards', () => {
  const status = signal<AuthStatus>('signedOut');
  const route = {} as ActivatedRouteSnapshot;
  const state = (url: string) => ({ url }) as RouterStateSnapshot;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: { status } }],
    });
  });

  function run(guard: typeof authGuard, url = '/setup/countries'): boolean | UrlTree {
    return TestBed.runInInjectionContext(() => guard(route, state(url))) as boolean | UrlTree;
  }

  function serialize(result: boolean | UrlTree): string | boolean {
    return result instanceof UrlTree ? TestBed.inject(Router).serializeUrl(result) : result;
  }

  it('authGuard lets signed-in users through', () => {
    status.set('signedIn');
    expect(run(authGuard)).toBeTrue();
  });

  it('authGuard sends signed-out users to sign-in with a return URL', () => {
    status.set('signedOut');
    expect(serialize(run(authGuard))).toBe('/signin?returnUrl=%2Fsetup%2Fcountries');
  });

  it('authGuard sends pending password changes to the change page', () => {
    status.set('passwordChangeRequired');
    expect(serialize(run(authGuard))).toBe('/change-password?returnUrl=%2Fsetup%2Fcountries');
  });

  it('guestGuard keeps signed-in users away from sign-in', () => {
    status.set('signedIn');
    expect(serialize(run(guestGuard))).toBe('/');
    status.set('signedOut');
    expect(run(guestGuard)).toBeTrue();
  });

  it('passwordChangeGuard only allows pending password changes', () => {
    status.set('passwordChangeRequired');
    expect(run(passwordChangeGuard)).toBeTrue();
    status.set('signedIn');
    expect(serialize(run(passwordChangeGuard))).toBe('/');
    status.set('signedOut');
    expect(serialize(run(passwordChangeGuard))).toBe('/signin');
  });
});
