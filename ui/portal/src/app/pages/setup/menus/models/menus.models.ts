/** Contracts of /api/menus (legacy Menu Master, dbo.menu). Flags are "Y"/"N"; rowVersion is base64, sent back as read. */
export type Flag = 'Y' | 'N';

export interface MenuMasterDto {
  menuId: number;
  menuName: string;
  menuDesc?: string | null;
  displayMenuName: string;
  /** Null (or 0 in a few legacy rows) for a top-level menu. */
  parentMenuId?: number | null;
  parentMenuName?: string | null;
  activeInd: Flag;
  displayInd: Flag;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  lastUpdateUserName?: string | null;
  rowVersion: string;
  /** Sub-menus; a menu with sub-menus cannot be deleted. */
  childCount: number;
}

export interface MenuCreateRequest {
  menuName: string;
  menuDesc: string | null;
  displayMenuName: string;
  parentMenuId: number | null;
  activeInd: Flag;
  displayInd: Flag;
}

export interface MenuUpdateRequest extends MenuCreateRequest {
  rowVersion: string;
}

/** A menu of the Parent Name list (legacy GetParentList: every menu ordered by name). */
export interface MenuOption {
  menuId: number;
  menuName: string;
  parentMenuId?: number | null;
}

/** Legacy menu name of the screen (View for reads, Update for writes). */
export const MENU_MASTER_MENU = 'Menu Master';

export const MENU_NAME_MAX = 50;
export const MENU_DESC_MAX = 100;
