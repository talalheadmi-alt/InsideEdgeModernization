import { Injectable, effect, inject } from '@angular/core';
import { Observable, catchError, map, of, shareReplay } from 'rxjs';
import { PermissionLevel } from '../auth/auth.models';
import { AuthService } from '../auth/auth.service';
import { MenuApiService } from './menu-api.service';
import { MenuNode } from './menu.models';

/** The permission level of the legacy menu item with this name (case-insensitive), or 'None' when it is not in the tree. */
export function levelOfMenu(nodes: MenuNode[], menuName: string): PermissionLevel {
  const wanted = menuName.trim().toLowerCase();
  for (const node of nodes) {
    if (node.menuName.trim().toLowerCase() === wanted) return node.level;
    const inner = levelOfMenu(node.children ?? [], menuName);
    if (inner !== 'None') return inner;
  }
  return 'None';
}

/**
 * The signed-in user's View/Update level for a legacy menu item (GET /api/me/menu, cached per user).
 * Screens use it to hide write actions without Update; the API enforces the same permission.
 */
@Injectable({ providedIn: 'root' })
export class MenuPermissionService {
  private readonly api = inject(MenuApiService);
  private menu$: Observable<MenuNode[]> | null = null;

  constructor() {
    const auth = inject(AuthService);
    effect(() => {
      auth.user()?.employeeId;
      this.menu$ = null;
    });
  }

  /** Emits once. A menu that cannot be loaded gives 'View' so write actions stay hidden. */
  levelOf(menuName: string): Observable<PermissionLevel> {
    this.menu$ ??= this.api.menu().pipe(
      map((response) => response.items ?? []),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    return this.menu$.pipe(
      map((items) => levelOfMenu(items, menuName)),
      catchError(() => {
        this.menu$ = null;
        return of<PermissionLevel>('View');
      }),
    );
  }
}
