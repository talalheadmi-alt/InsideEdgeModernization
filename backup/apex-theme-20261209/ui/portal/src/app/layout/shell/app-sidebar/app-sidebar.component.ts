import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterModule } from '@angular/router';
import { combineLatest, filter, map } from 'rxjs';
import { NavNode } from '../../../core/navigation/menu.models';
import { NavigationService, filterTree } from '../../../core/navigation/navigation.service';
import { CustomizeService } from '../../../core/services/customize.service';
import { SidebarService } from '../../../core/services/sidebar.service';
import { ButtonComponent } from '../../../shared/components/ui/button/button.component';
import { SafeHtmlPipe } from '../../../shared/pipe/safe-html.pipe';

interface FixedLink {
  name: string;
  path: string;
  /** Local SVG markup (never server data). */
  icon: string;
}

const DASHBOARD_ICON = `<svg width="1em" height="1em" viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg"><path fill-rule="evenodd" clip-rule="evenodd" d="M5.5 3.25C4.25736 3.25 3.25 4.25736 3.25 5.5V8.99998C3.25 10.2426 4.25736 11.25 5.5 11.25H9C10.2426 11.25 11.25 10.2426 11.25 8.99998V5.5C11.25 4.25736 10.2426 3.25 9 3.25H5.5ZM4.75 5.5C4.75 5.08579 5.08579 4.75 5.5 4.75H9C9.41421 4.75 9.75 5.08579 9.75 5.5V8.99998C9.75 9.41419 9.41421 9.74998 9 9.74998H5.5C5.08579 9.74998 4.75 9.41419 4.75 8.99998V5.5ZM5.5 12.75C4.25736 12.75 3.25 13.7574 3.25 15V18.5C3.25 19.7426 4.25736 20.75 5.5 20.75H9C10.2426 20.75 11.25 19.7427 11.25 18.5V15C11.25 13.7574 10.2426 12.75 9 12.75H5.5ZM4.75 15C4.75 14.5858 5.08579 14.25 5.5 14.25H9C9.41421 14.25 9.75 14.5858 9.75 15V18.5C9.75 18.9142 9.41421 19.25 9 19.25H5.5C5.08579 19.25 4.75 18.9142 4.75 18.5V15ZM12.75 5.5C12.75 4.25736 13.7574 3.25 15 3.25H18.5C19.7426 3.25 20.75 4.25736 20.75 5.5V8.99998C20.75 10.2426 19.7426 11.25 18.5 11.25H15C13.7574 11.25 12.75 10.2426 12.75 8.99998V5.5ZM15 4.75C14.5858 4.75 14.25 5.08579 14.25 5.5V8.99998C14.25 9.41419 14.5858 9.74998 15 9.74998H18.5C18.9142 9.74998 19.25 9.41419 19.25 8.99998V5.5C19.25 5.08579 18.9142 4.75 18.5 4.75H15ZM15 12.75C13.7574 12.75 12.75 13.7574 12.75 15V18.5C12.75 19.7426 13.7574 20.75 15 20.75H18.5C19.7426 20.75 20.75 19.7427 20.75 18.5V15C20.75 13.7574 19.7426 12.75 18.5 12.75H15ZM14.25 15C14.25 14.5858 14.5858 14.25 15 14.25H18.5C18.9142 14.25 19.25 14.5858 19.25 15V18.5C19.25 18.9142 18.9142 19.25 18.5 19.25H15C14.5858 19.25 14.25 18.9142 14.25 18.5V15Z" fill="currentColor"></path></svg>`;
const PROFILE_ICON = `<svg width="1em" height="1em" viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg"><path fill-rule="evenodd" clip-rule="evenodd" d="M12 3.5C7.30558 3.5 3.5 7.30558 3.5 12C3.5 14.1526 4.3002 16.1184 5.61936 17.616C6.17279 15.3096 8.24852 13.5955 10.7246 13.5955H13.2746C15.7509 13.5955 17.8268 15.31 18.38 17.6167C19.6996 16.119 20.5 14.153 20.5 12C20.5 7.30558 16.6944 3.5 12 3.5ZM17.0246 18.8566V18.8455C17.0246 16.7744 15.3457 15.0955 13.2746 15.0955H10.7246C8.65354 15.0955 6.97461 16.7744 6.97461 18.8455V18.856C8.38223 19.8895 10.1198 20.5 12 20.5C13.8798 20.5 15.6171 19.8898 17.0246 18.8566ZM2 12C2 6.47715 6.47715 2 12 2C17.5228 2 22 6.47715 22 12C22 17.5228 17.5228 22 12 22C6.47715 22 2 17.5228 2 12ZM11.9991 7.25C10.8847 7.25 9.98126 8.15342 9.98126 9.26784C9.98126 10.3823 10.8847 11.2857 11.9991 11.2857C13.1135 11.2857 14.0169 10.3823 14.0169 9.26784C14.0169 8.15342 13.1135 7.25 11.9991 7.25ZM8.48126 9.26784C8.48126 7.32499 10.0563 5.75 11.9991 5.75C13.9419 5.75 15.5169 7.32499 15.5169 9.26784C15.5169 11.2107 13.9419 12.7857 11.9991 12.7857C10.0563 12.7857 8.48126 11.2107 8.48126 9.26784Z" fill="currentColor"></path></svg>`;

/** Path part of a URL, without query or fragment. */
function pathOf(url: string): string {
  return url.split(/[?#]/)[0] || '/';
}

/** True when the current URL is the link or below it (prefix match, so /setup/x?page=2 highlights /setup/x). */
export function isUrlActive(currentUrl: string, link: string): boolean {
  const current = pathOf(currentUrl);
  if (link === '/') return current === '/';
  return current === link || current.startsWith(link + '/');
}

/** Ids of the folders above the first link that matches the URL. */
export function foldersAbove(nodes: NavNode[], currentUrl: string, trail: string[] = []): string[] | null {
  for (const node of nodes) {
    if (node.children.length) {
      const found = foldersAbove(node.children, currentUrl, [...trail, node.id]);
      if (found) return found;
    } else if (node.url && isUrlActive(currentUrl, node.url)) {
      return trail;
    }
  }
  return null;
}

@Component({
  selector: 'app-sidebar',
  imports: [ButtonComponent, CommonModule, RouterModule, SafeHtmlPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './app-sidebar.component.html',
})
export class AppSidebarComponent {
  readonly sidebarService = inject(SidebarService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  readonly navigation = inject(NavigationService);
  readonly customize = inject(CustomizeService);

  readonly fixedLinks: FixedLink[] = [
    { name: 'Dashboard', path: '/', icon: DASHBOARD_ICON },
    { name: 'My Profile', path: '/profile', icon: PROFILE_ICON },
  ];

  readonly isExpanded$ = this.sidebarService.isExpanded$;
  readonly isMobileOpen$ = this.sidebarService.isMobileOpen$;
  readonly isHovered$ = this.sidebarService.isHovered$;

  /** Labels are shown when the sidebar is wide (expanded, hovered or open on mobile). */
  readonly wide = toSignal(
    combineLatest([this.isExpanded$, this.isMobileOpen$, this.isHovered$]).pipe(map(([a, b, c]) => a || b || c)),
    { initialValue: true },
  );

  readonly currentUrl = signal(this.router.url);
  readonly filterText = signal('');
  private readonly openFolders = signal<ReadonlySet<string>>(new Set());

  readonly tree = computed(() => filterTree(this.navigation.items(), this.filterText()));

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((event) => this.currentUrl.set(event.urlAfterRedirects));

    // Open the folders above the current page when the menu loads or the page changes.
    effect(() => {
      const items = this.navigation.items();
      const url = this.currentUrl();
      untracked(() => {
        const folders = foldersAbove(items, url);
        if (folders?.length) {
          this.openFolders.update((open) => new Set([...open, ...folders]));
        }
      });
    });
  }

  isActive(link: string): boolean {
    return isUrlActive(this.currentUrl(), link);
  }

  /** A folder is highlighted when the current page is inside it. */
  containsActive(node: NavNode): boolean {
    return node.children.some((child) => (child.children.length ? this.containsActive(child) : !!child.url && this.isActive(child.url)));
  }

  isOpen(node: NavNode): boolean {
    return this.filterText().trim() !== '' || this.openFolders().has(node.id);
  }

  /** Opens or closes a folder. Opening a top-level folder closes the other top-level ones. */
  toggle(node: NavNode, depth: number): void {
    this.openFolders.update((open) => {
      const next = new Set(open);
      if (next.has(node.id)) {
        next.delete(node.id);
      } else {
        if (depth === 0) {
          for (const root of this.navigation.items()) next.delete(root.id);
        }
        next.add(node.id);
      }
      return next;
    });
  }

  onFilter(event: Event): void {
    this.filterText.set((event.target as HTMLInputElement).value);
  }

  onSidebarMouseEnter(): void {
    this.isExpanded$
      .subscribe((expanded) => {
        if (!expanded) {
          this.sidebarService.setHovered(true);
        }
      })
      .unsubscribe();
  }

  onLinkClick(): void {
    this.isMobileOpen$
      .subscribe((isMobile) => {
        if (isMobile) {
          this.sidebarService.setMobileOpen(false);
        }
      })
      .unsubscribe();
  }

  retry(): void {
    this.navigation.reload();
  }
}
