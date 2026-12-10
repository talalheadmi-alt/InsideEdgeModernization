import { DOCUMENT } from '@angular/common';
import { DestroyRef, EnvironmentInjector, Injectable, afterNextRender, inject } from '@angular/core';
import {
  ActivatedRouteSnapshot,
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

/** `page-forward` from the landing page to sign-in, `page-back` for the way back, null for any other navigation. */
export function pageTransitionType(from: RouterStateSnapshot, to: RouterStateSnapshot): PageTransitionType | null {
  const fromPath = leafPath(from.root);
  const toPath = leafPath(to.root);
  if (fromPath === LANDING_PATH && toPath === SIGN_IN_PATH) return 'page-forward';
  if (fromPath === SIGN_IN_PATH && toPath === LANDING_PATH) return 'page-back';
  return null;
}

/**
 * Cross-fades the landing page and the sign-in page with the View Transitions API.
 * Only navigations between these two pages animate. Browsers without the API navigate without animation.
 */
@Injectable({ providedIn: 'root' })
export class PageTransitionService {
  private readonly document = inject(DOCUMENT);
  private readonly router = inject(Router);
  private readonly injector = inject(EnvironmentInjector);
  private lastPopStateAnimated = false;

  constructor() {
    // The guard creates this service when someone first leaves either page,
    // so the listener is in place before any back or forward move between them.
    const win = this.document.defaultView;
    const onPopState = (event: PopStateEvent) => (this.lastPopStateAnimated = event.hasUAVisualTransition === true);
    win?.addEventListener('popstate', onPopState);
    inject(DestroyRef).onDestroy(() => win?.removeEventListener('popstate', onPopState));
  }

  /**
   * Starts the transition when the navigation goes between the two pages. The navigation waits until the
   * browser has captured the current page, and the browser animates once the new page has rendered.
   */
  start(from: RouterStateSnapshot, to: RouterStateSnapshot): true | Promise<true> {
    const type = pageTransitionType(from, to);
    if (!type || typeof this.document.startViewTransition !== 'function' || this.animatedByBrowser()) return true;

    return new Promise<true>((proceed) => {
      const transition = this.document.startViewTransition(() => {
        const rendered = this.navigationRendered();
        proceed(true);
        return rendered;
      });
      transition.types?.add(type);
      // Rejects when the browser skips the animation, for example in a hidden tab. The navigation still completes.
      transition.ready.catch(() => undefined);
    });
  }

  /** A back or forward swipe that the browser already animated (iOS Safari, Android) must not animate twice. */
  private animatedByBrowser(): boolean {
    return this.lastPopStateAnimated && this.router.currentNavigation()?.trigger === 'popstate';
  }

  /** Resolves after the current navigation has finished and Angular has rendered the result. */
  private navigationRendered(): Promise<void> {
    return new Promise((resolve) => {
      const afterRender = () => afterNextRender({ read: () => setTimeout(resolve) }, { injector: this.injector });
      if (!this.router.currentNavigation()) {
        afterRender();
        return;
      }
      this.router.events
        .pipe(
          filter(
            (event) =>
              event instanceof NavigationEnd ||
              event instanceof NavigationCancel ||
              event instanceof NavigationError ||
              event instanceof NavigationSkipped,
          ),
          take(1),
        )
        .subscribe(afterRender);
    });
  }
}

/** canDeactivate guard on the landing and sign-in routes: plays the transition between them. */
export const pageTransitionGuard: CanDeactivateFn<unknown> = (_component, _route, currentState, nextState) =>
  inject(PageTransitionService).start(currentState, nextState);

function leafPath(route: ActivatedRouteSnapshot): string | undefined {
  let leaf = route;
  while (leaf.firstChild) leaf = leaf.firstChild;
  return leaf.routeConfig?.path;
}
