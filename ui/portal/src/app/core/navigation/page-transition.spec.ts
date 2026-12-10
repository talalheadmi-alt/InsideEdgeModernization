import { Location } from '@angular/common';
import { provideLocationMocks } from '@angular/common/testing';
import { Component, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { CanActivateFn, NavigationEnd, Router, Routes, provideRouter } from '@angular/router';
import { filter, firstValueFrom } from 'rxjs';
import { PageTransitionService, pageTransitionGuard } from './page-transition';

@Component({ template: '' })
class StubPageComponent {}

let signedIn = true;
/** Stands in for authGuard: signed-out visitors go to the landing page. */
const portalGuard: CanActivateFn = () => signedIn || inject(Router).createUrlTree(['/welcome']);

const routes: Routes = [
  { path: 'welcome', component: StubPageComponent, canDeactivate: [pageTransitionGuard] },
  {
    path: '',
    component: StubPageComponent,
    canActivate: [portalGuard],
    children: [
      { path: '', pathMatch: 'full', component: StubPageComponent },
      { path: 'setup/vendors', component: StubPageComponent },
    ],
  },
  { path: 'signin', component: StubPageComponent, canDeactivate: [pageTransitionGuard] },
  { path: 'forgot-password', component: StubPageComponent },
];

interface StartedTransition {
  types: Set<string>;
  /** What the browser does once it has captured the current page. */
  runUpdate: () => Promise<unknown>;
  skipTransition: jasmine.Spy;
}

const settle = () => new Promise<void>((resolve) => setTimeout(resolve));

async function waitFor(condition: () => boolean): Promise<void> {
  for (let attempt = 0; attempt < 20 && !condition(); attempt++) await settle();
}

function popState(animatedByBrowser: boolean): PopStateEvent {
  const event = new PopStateEvent('popstate');
  Object.defineProperty(event, 'hasUAVisualTransition', { value: animatedByBrowser });
  return event;
}

describe('pageTransitionGuard', () => {
  let router: Router;
  let started: StartedTransition[];

  beforeEach(() => {
    signedIn = true;
    TestBed.configureTestingModule({ providers: [provideRouter(routes), provideLocationMocks()] });
    router = TestBed.inject(Router);
    router.setUpLocationChangeListener();
    TestBed.inject(PageTransitionService);
    started = [];
  });

  // A real view transition crashes headless Chrome while the Jasmine HTML reporter is on, so the tests fake the browser's part.
  function fakeViewTransitions(): void {
    spyOn(document, 'startViewTransition').and.callFake((update) => {
      const types = new Set<string>();
      const skipTransition = jasmine.createSpy('skipTransition');
      started.push({ types, skipTransition, runUpdate: async () => (update as ViewTransitionUpdateCallback)() });
      return {
        types,
        skipTransition,
        ready: Promise.resolve(),
        finished: Promise.resolve(),
        updateCallbackDone: Promise.resolve(),
      } as unknown as ViewTransition;
    });
  }

  function typesOf(transitions: StartedTransition[]): string[][] {
    return transitions.map((transition) => [...transition.types]);
  }

  /** Goes from the landing page to sign-in, playing the browser's part of the transition. */
  async function enterSignIn(): Promise<void> {
    await router.navigateByUrl('/welcome');
    const navigation = router.navigateByUrl('/signin');
    await waitFor(() => started.length === 1);
    void started[0].runUpdate();
    await navigation;
  }

  /** Leaves sign-in for a portal page, as a successful sign-in does, playing the browser's part of any transition. */
  async function signInTo(url: string): Promise<boolean> {
    await router.navigateByUrl('/signin');
    const navigation = router.navigateByUrl(url);
    await waitFor(() => started.length === 1);
    void started[0]?.runUpdate();
    return navigation;
  }

  it('moves forward from the landing page to sign-in once the browser has captured the page', async () => {
    fakeViewTransitions();
    await router.navigateByUrl('/welcome');

    let navigated = false;
    const navigation = router.navigateByUrl('/signin').then((result) => (navigated = result));
    await waitFor(() => started.length === 1);

    expect(typesOf(started)).toEqual([['page-forward']]);
    expect(navigated).withContext('waits for the capture').toBeFalse();

    const updated = started[0].runUpdate();
    await navigation;

    expect(navigated).toBeTrue();
    expect(router.url).toBe('/signin');

    TestBed.tick();
    await expectAsync(updated).withContext('the new page is captured after it renders').toBeResolved();
  });

  it('moves back from sign-in to the landing page', async () => {
    fakeViewTransitions();
    await router.navigateByUrl('/signin');

    const navigation = router.navigateByUrl('/welcome');
    await waitFor(() => started.length === 1);
    void started[0].runUpdate();

    expect(await navigation).toBeTrue();
    expect(typesOf(started)).toEqual([['page-back']]);
    expect(router.url).toBe('/welcome');
  });

  it('moves forward from sign-in to the dashboard', async () => {
    fakeViewTransitions();

    expect(await signInTo('/')).toBeTrue();
    expect(typesOf(started)).toEqual([['page-forward']]);
    expect(router.url).toBe('/');
  });

  it('moves forward from sign-in to the portal page the visitor signed in for', async () => {
    fakeViewTransitions();

    expect(await signInTo('/setup/vendors')).toBeTrue();
    expect(typesOf(started)).toEqual([['page-forward']]);
  });

  it('skips the portal transition for a signed-out visitor and plays the redirect to the landing page', async () => {
    fakeViewTransitions();
    signedIn = false;
    await router.navigateByUrl('/signin');

    const navigation = router.navigateByUrl('/');
    await waitFor(() => started.length === 1);
    const skipped = started[0].runUpdate();
    await waitFor(() => started.length === 2);

    expect(typesOf(started)).toEqual([['page-forward'], ['page-back']]);
    expect(started[0].skipTransition).toHaveBeenCalled();
    await expectAsync(skipped).toBeResolved();

    void started[1].runUpdate();
    expect(await navigation).toBeTrue();
    expect(router.url).toBe('/welcome');
    expect(started[1].skipTransition).not.toHaveBeenCalled();
  });

  it('keeps other navigations instant', async () => {
    fakeViewTransitions();
    await router.navigateByUrl('/signin');

    expect(await router.navigateByUrl('/forgot-password')).toBeTrue();
    expect(started).toEqual([]);
  });

  it('navigates without animation when the browser has no View Transitions API', async () => {
    Object.defineProperty(document, 'startViewTransition', { configurable: true, value: undefined });
    try {
      await router.navigateByUrl('/welcome');

      expect(await router.navigateByUrl('/signin')).toBeTrue();
      expect(router.url).toBe('/signin');
    } finally {
      delete (document as unknown as Record<string, unknown>)['startViewTransition'];
    }
  });

  it('animates the browser back button', async () => {
    fakeViewTransitions();
    await enterSignIn();

    const backDone = firstValueFrom(router.events.pipe(filter((event) => event instanceof NavigationEnd)));
    window.dispatchEvent(popState(false));
    TestBed.inject(Location).back();
    await waitFor(() => started.length === 2);

    expect(typesOf(started)).toEqual([['page-forward'], ['page-back']]);

    void started[1].runUpdate();
    await backDone;
    expect(router.url).toBe('/welcome');
  });

  it('leaves a back swipe that the browser already animated alone', async () => {
    fakeViewTransitions();
    await enterSignIn();

    const backDone = firstValueFrom(router.events.pipe(filter((event) => event instanceof NavigationEnd)));
    window.dispatchEvent(popState(true));
    TestBed.inject(Location).back();
    await backDone;

    expect(router.url).toBe('/welcome');
    expect(started.length).toBe(1);
  });
});
