import { DOCUMENT } from '@angular/common';
import { DestroyRef, EnvironmentInjector, Injectable, afterNextRender, inject } from '@angular/core';
import {
  CanDeactivateFn,
  NavigationCancel,
  NavigationEnd,
  NavigationError,
  NavigationSkipped,
  Router,
  RouterStateSnapshot,
} from '@angular/router';
import { filter, take } from 'rxjs';

/** View transition types animated in styles.css. */
export type PageTransitionType = 'page-forward' | 'page-back';

const LANDING_PATH = 'welcome';
const SIGN_IN_PATH = 'signin';
/** The portal shell (AppLayoutComponent) is the top-level route with the empty path. Every signed-in page is inside it. */
const PORTAL_PATH = '';

/**
 * `page-forward` from the landing page to sign-in and from sign-in into the portal,
 * `page-back` from sign-in to the landing page, null for any other navigation.
 */
export function pageTransitionType(from: RouterStateSnapshot, to: RouterStateSnapshot): PageTransitionType | null {
  const fromPath = topLevelPath(from);
  const toPath = topLevelPath(to);
  if (fromPath === LANDING_PATH && toPath === SIGN_IN_PATH) return 'page-forward';
  if (fromPath === SIGN_IN_PATH && toPath === PORTAL_PATH) return 'page-forward';
  if (fromPath === SIGN_IN_PATH && toPath === LANDING_PATH) return 'page-back';
  return null;
}

/**
 * Cross-fades the landing page, the sign-in page and the portal with the View Transitions API.
 * Only the moves listed in pageTransitionType animate. Browsers without the API navigate without animation.
 */
@Injectable({ providedIn: 'root' })
export class PageTransitionService {
  private readonly document = inject(DOCUMENT);
  private readonly router = inject(Router);
  private readonly injector = inject(EnvironmentInjector);
  private lastPopStateAnimated = false;

  constructor() {
    // The guard creates this service when someone first leaves the landing or sign-in page,
    // so the listener is in place before any back or forward move between them.
    const win = this.document.defaultView;
    const onPopState = (event: PopStateEvent) => (this.lastPopStateAnimated = event.hasUAVisualTransition === true);
    win?.addEventListener('popstate', onPopState);
    inject(DestroyRef).onDestroy(() => win?.removeEventListener('popstate', onPopState));
  }

  /**
   * Starts the transition when the navigation is one of the animated moves. The navigation waits until the
   * browser has captured the current page, and the browser animates once the new page has rendered.
   */
  start(from: RouterStateSnapshot, to: RouterStateSnapshot): true | Promise<true> {
    const type = pageTransitionType(from, to);
    if (!type || typeof this.document.startViewTransition !== 'function' || this.animatedByBrowser()) return true;

    return new Promise<true>((proceed) => {
      const transition = this.document.startViewTransition(() => {
        const done = this.afterNavigation(transition);
        proceed(true);
        return done;
      });
      transition.types?.add(type);
      // Rejects when the transition is skipped, for example in a hidden tab. The navigation still completes.
      transition.ready.catch(() => undefined);
    });
  }

  /** A back or forward swipe that the browser already animated (iOS Safari, Android) must not animate twice. */
  private animatedByBrowser(): boolean {
    return this.lastPopStateAnimated && this.router.currentNavigation()?.trigger === 'popstate';
  }

  /**
   * Resolves once the navigation has finished and Angular has rendered the new page. A navigation that is
   * redirected or fails has no new page, so its transition is skipped. For example, the sign-in logo links to
   * the portal, which sends a signed-out visitor to the landing page; that redirect plays its own transition.
   */
  private afterNavigation(transition: ViewTransition): Promise<void> {
    return new Promise((resolve) => {
      const skip = () => {
        transition.skipTransition();
        resolve();
      };
      if (!this.router.currentNavigation()) {
        skip();
        return;
      }
      this.router.events.pipe(filter(isNavigationOutcome), take(1)).subscribe((event) => {
        if (event instanceof NavigationEnd) {
          afterNextRender({ read: () => setTimeout(resolve) }, { injector: this.injector });
        } else {
          skip();
        }
      });
    });
  }
}

/** canDeactivate guard on the landing and sign-in routes: plays the transitions that start from them. */
export const pageTransitionGuard: CanDeactivateFn<unknown> = (_component, _route, currentState, nextState) =>
  inject(PageTransitionService).start(currentState, nextState);

function topLevelPath(state: RouterStateSnapshot): string | undefined {
  return state.root.firstChild?.routeConfig?.path;
}

function isNavigationOutcome(event: unknown): event is NavigationEnd | NavigationCancel | NavigationError | NavigationSkipped {
  return (
    event instanceof NavigationEnd ||
    event instanceof NavigationCancel ||
    event instanceof NavigationError ||
    event instanceof NavigationSkipped
  );
}
