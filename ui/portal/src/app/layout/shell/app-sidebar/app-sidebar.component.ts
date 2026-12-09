import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterModule } from '@angular/router';
import { combineLatest, filter, map } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { NavNode } from '../../../core/navigation/menu.models';
import { NavigationService, filterTree } from '../../../core/navigation/navigation.service';
import { CustomizeService } from '../../../core/services/customize.service';
import { SidebarService } from '../../../core/services/sidebar.service';
import { ButtonComponent } from '../../../shared/components/ui/button/button.component';
import { SafeHtmlPipe } from '../../../shared/pipe/safe-html.pipe';
import { initialsOf } from '../../../shared/utils/format';
import { MENU_ICONS, menuIcon } from './menu-icons';

interface FixedLink {
  name: string;
  path: string;
  /** Local SVG markup (never server data). */
  icon: string;
}

/** Collapsible groups of the sidebar. */
export type SidebarSection = 'overview' | 'insidedge';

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
  private readonly auth = inject(AuthService);

  readonly fixedLinks: FixedLink[] = [
    { name: 'Dashboard', path: '/', icon: MENU_ICONS.dashboard },
    { name: 'My Profile', path: '/profile', icon: MENU_ICONS.profile },
  ];

  readonly user = this.auth.user;
  readonly initials = computed(() => initialsOf(this.user()?.displayName ?? ''));
  private readonly closedSections = signal<ReadonlySet<SidebarSection>>(new Set());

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

  /** Full title of the hovered or focused menu entry when its label is cut off; position in px relative to the sidebar. */
  readonly tip = signal<{ text: string; top: number; start: number } | null>(null);

  readonly tree = computed(() => filterTree(this.navigation.items(), this.filterText()));

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((event) => {
        this.currentUrl.set(event.urlAfterRedirects);
        this.hideTip();
      });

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

  /** Icon of a top-level legacy entry, picked from its label. */
  iconFor(node: NavNode): string {
    return menuIcon(node.label, node.children.length > 0);
  }

  /** Sections are always open on the narrow rail and while filtering the menu. */
  isSectionOpen(section: SidebarSection): boolean {
    if (!this.wide()) return true;
    if (section === 'insidedge' && this.filterText().trim() !== '') return true;
    return !this.closedSections().has(section);
  }

  toggleSection(section: SidebarSection): void {
    this.closedSections.update((closed) => {
      const next = new Set(closed);
      if (next.has(section)) next.delete(section);
      else next.add(section);
      return next;
    });
  }

  /**
   * Shows the full title beside a menu entry, but only when it is hidden:
   * the label is cut off, or the sidebar is the narrow icon rail.
   */
  showTip(event: Event): void {
    const entry = (event.target as HTMLElement | null)?.closest<HTMLElement>('[data-tip]');
    const aside = entry?.closest('aside');
    if (!entry || !aside) {
      this.hideTip();
      return;
    }
    const label = entry.querySelector<HTMLElement>('[data-tip-label]');
    const hidden = !this.wide() || (!!label && label.scrollWidth > label.clientWidth);
    if (!hidden) {
      this.hideTip();
      return;
    }
    const text = entry.getAttribute('data-tip') ?? '';
    if (this.tip()?.text === text) return;
    const box = aside.getBoundingClientRect();
    const rect = entry.getBoundingClientRect();
    const rtl = getComputedStyle(aside).direction === 'rtl';
    this.tip.set({
      text,
      top: rect.top - box.top + rect.height / 2,
      start: (rtl ? box.right - rect.left : rect.right - box.left) + 8,
    });
  }

  hideTip(): void {
    if (this.tip()) this.tip.set(null);
  }

  signOut(): void {
    void this.auth.logout();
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
