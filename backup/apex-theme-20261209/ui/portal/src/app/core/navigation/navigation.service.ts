import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { Subscription } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { MenuApiService } from './menu-api.service';
import { MENU_SCREENS } from './menu-screens';
import { MenuNode, NavNode, NavSearchResult } from './menu.models';

export type MenuStatus = 'idle' | 'loading' | 'loaded' | 'error';

/** URL of the web screen a legacy menu item opens, or null when it has none yet. */
export function screenUrl(node: MenuNode, screens: Readonly<Record<string, string>> = MENU_SCREENS): string | null {
  if (node.setupRoute) return `/setup/${node.setupRoute}`;
  return screens[node.menuName.trim().toLowerCase()] ?? null;
}

/** Menu text without the WinForms shortcut marker: "&Maintain" becomes "Maintain", "&&" a literal "&". */
export function cleanMenuLabel(text: string): string {
  return text.replace(/&(&?)/g, '$1').trim();
}

/** Keeps items that open a web screen and the folders above them; drops everything else. */
export function pruneMenu(nodes: MenuNode[], screens: Readonly<Record<string, string>> = MENU_SCREENS): NavNode[] {
  const result: NavNode[] = [];
  for (const node of nodes) {
    const url = screenUrl(node, screens);
    const children = pruneMenu(node.children ?? [], screens);
    const id = `menu-${node.menuId}`;
    const label = cleanMenuLabel(node.displayName);
    if (children.length) {
      // An item that is both a screen and a folder: its own screen becomes the first child.
      const own = url ? [{ id: `${id}-self`, label, url, children: [] }] : [];
      result.push({ id, label, url: null, children: [...own, ...children] });
    } else if (url) {
      result.push({ id, label, url, children: [] });
    }
  }
  return result;
}

/** Every link with the folders above it, for searching. */
export function flattenMenu(nodes: NavNode[], path: string[] = []): NavSearchResult[] {
  return nodes.flatMap((node) =>
    node.children.length
      ? flattenMenu(node.children, [...path, node.label])
      : node.url
        ? [{ id: node.id, label: node.label, url: node.url, path }]
        : [],
  );
}

/** Links whose label or folder path contains every word of the term. */
export function searchMenu(index: NavSearchResult[], term: string, limit = 20): NavSearchResult[] {
  const words = term.trim().toLowerCase().split(/\s+/).filter(Boolean);
  if (!words.length) return [];
  return index
    .filter((item) => {
      const text = `${item.label} ${item.path.join(' ')}`.toLowerCase();
      return words.every((word) => text.includes(word));
    })
    .slice(0, limit);
}

/** The tree filtered to links matching the term, keeping their folders. */
export function filterTree(nodes: NavNode[], term: string): NavNode[] {
  const needle = term.trim().toLowerCase();
  if (!needle) return nodes;
  const result: NavNode[] = [];
  for (const node of nodes) {
    if (node.children.length) {
      const children = node.label.toLowerCase().includes(needle) ? node.children : filterTree(node.children, term);
      if (children.length) result.push({ ...node, children });
    } else if (node.label.toLowerCase().includes(needle)) {
      result.push(node);
    }
  }
  return result;
}

/** The legacy menu of the signed-in user, loaded once per session. */
@Injectable({ providedIn: 'root' })
export class NavigationService {
  private readonly api = inject(MenuApiService);
  private readonly auth = inject(AuthService);
  private readonly itemsState = signal<NavNode[]>([]);
  private readonly statusState = signal<MenuStatus>('idle');
  private loadedFor: number | null = null;
  private request?: Subscription;

  readonly items = this.itemsState.asReadonly();
  readonly status = this.statusState.asReadonly();
  readonly searchIndex = computed(() => flattenMenu(this.itemsState()));

  constructor() {
    effect(() => {
      const signedIn = this.auth.status() === 'signedIn';
      const employeeId = this.auth.user()?.employeeId ?? null;
      untracked(() => {
        if (signedIn && employeeId !== null) {
          if (this.loadedFor !== employeeId) this.load(employeeId);
        } else {
          this.reset();
        }
      });
    });
  }

  /** Reloads the menu (for example after a permission change). */
  reload(): void {
    const employeeId = this.auth.user()?.employeeId;
    if (employeeId !== undefined) this.load(employeeId);
  }

  search(term: string, limit = 20): NavSearchResult[] {
    return searchMenu(this.searchIndex(), term, limit);
  }

  /** Breadcrumb items (folders) above the item that opens a setup table. */
  trailFor(setupRoute: string): { label: string }[] {
    const url = `/setup/${setupRoute}`.toLowerCase();
    const hit = this.searchIndex().find((item) => item.url.toLowerCase() === url);
    return hit ? hit.path.map((label) => ({ label })) : [{ label: 'Setup' }];
  }

  private load(employeeId: number): void {
    this.request?.unsubscribe();
    this.loadedFor = employeeId;
    this.statusState.set('loading');
    this.request = this.api.menu().subscribe({
      next: (response) => {
        this.itemsState.set(pruneMenu(response.items ?? []));
        this.statusState.set('loaded');
      },
      error: () => {
        this.loadedFor = null;
        this.statusState.set('error');
      },
    });
  }

  private reset(): void {
    this.request?.unsubscribe();
    this.loadedFor = null;
    this.itemsState.set([]);
    this.statusState.set('idle');
  }
}
