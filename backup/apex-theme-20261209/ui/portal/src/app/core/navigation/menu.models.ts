import { PermissionLevel } from '../auth/auth.models';

/** One item of GET /api/me/menu: the legacy menu tree, already filtered by the user's permissions. */
export interface MenuNode {
  menuId: number;
  menuName: string;
  displayName: string;
  /** "None" for folders the user sees only because something inside is permitted. */
  level: PermissionLevel;
  /** Setup table opened by this item (route below /api), or null. */
  setupRoute: string | null;
  children: MenuNode[];
}

export interface MenuResponse {
  items: MenuNode[];
}

/** A sidebar entry: a link (url) or a folder (children). */
export interface NavNode {
  id: string;
  label: string;
  url: string | null;
  children: NavNode[];
}

/** A search hit: a link with the folders above it. */
export interface NavSearchResult {
  id: string;
  label: string;
  url: string;
  path: string[];
}
