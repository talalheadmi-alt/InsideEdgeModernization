/** Contracts of /api/role-permissions (legacy menu "Assign Permission", role_oper_perm). */
export type PermissionCode = 'U' | 'V' | 'N';

export interface RoleOption {
  roleId: number;
  roleName: string;
  roleDesc?: string | null;
  activeInd: 'Y' | 'N';
}

/** A role's permission on one operation. rowVersion is base64, sent back with a change. */
export interface RolePermissionRow {
  operId: number;
  menuId: number;
  menuName: string;
  displayMenuName: string;
  parentMenuId?: number | null;
  operName: string;
  permission: PermissionCode;
  rowVersion: string;
}

export interface RolePermissions {
  roleId: number;
  roleName: string;
  /** The menu grid: each menu's own operation, ordered by menu name. */
  menus: RolePermissionRow[];
  /** The operation grid: the other operations, shown for the selected menu. */
  operations: RolePermissionRow[];
}

export interface RolePermissionChange {
  operId: number;
  permission: PermissionCode;
  rowVersion: string;
}

export interface SaveRolePermissionsResult {
  updated: number;
}

/** Legacy menu name of the screen (View for reads, Update for writes). */
export const ASSIGN_PERMISSION_MENU = 'Assign Permission';

export const PERMISSION_CODES: { code: PermissionCode; label: string }[] = [
  { code: 'U', label: 'Update' },
  { code: 'V', label: 'View' },
  { code: 'N', label: 'None' },
];
