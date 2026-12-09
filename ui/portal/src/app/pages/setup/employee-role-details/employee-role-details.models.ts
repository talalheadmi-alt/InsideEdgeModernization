/** Contracts of /api/employee-role-details (legacy menu "Employee Role Details"). */
export type PermissionCode = 'U' | 'V' | 'N';

export interface EmployeeSearchResult {
  employeeId: number;
  lastName: string;
  firstName: string;
  employeeTypeDescription?: string | null;
  activeIndicator?: string | null;
  regionDescription?: string | null;
}

export interface EmployeeRoleOption {
  roleId: number;
  roleName: string;
  roleDesc?: string | null;
  activeInd: 'Y' | 'N';
}

export interface EmployeeRoles {
  employeeId: number;
  employeeName: string;
  activeIndicator?: string | null;
  roles: EmployeeRoleOption[];
}

/** A menu of the role's tree with the role's permission on it. */
export interface RoleMenuNode {
  menuId: number;
  parentMenuId?: number | null;
  menuName: string;
  displayMenuName: string;
  permission: PermissionCode;
}

export interface RoleMenuTreeNode extends RoleMenuNode {
  children: RoleMenuTreeNode[];
}

export interface CopyEmployeeRolesResult {
  toEmployeeId: number;
  added: number;
  alreadyAssigned: number;
}

/** Legacy menu name of the screen (View for reads, Update for writes). */
export const EMPLOYEE_ROLE_DETAILS_MENU = 'Employee Role Details';

/** Legacy message 1081. */
export const NO_ROLE_MESSAGE = 'This Employee have not been assigned a role yet.';
/** Legacy message 1025. */
export const INVALID_EMPLOYEE_MESSAGE = 'Please enter a valid Employee Id.';

/**
 * The legacy NodeInitiate: menus whose parent is not in the role's list start a branch (top-level menus first), and each
 * menu lists the menus whose parent it is.
 */
export function buildMenuTree(nodes: RoleMenuNode[]): RoleMenuTreeNode[] {
  const ids = new Set(nodes.map((n) => n.menuId));
  const children = new Map<number, RoleMenuNode[]>();
  for (const node of nodes) {
    const parent = node.parentMenuId ?? 0;
    if (parent && ids.has(parent) && parent !== node.menuId) {
      children.set(parent, [...(children.get(parent) ?? []), node]);
    }
  }
  const seen = new Set<number>();
  const build = (node: RoleMenuNode): RoleMenuTreeNode => {
    seen.add(node.menuId);
    return { ...node, children: (children.get(node.menuId) ?? []).filter((c) => !seen.has(c.menuId)).map(build) };
  };
  return nodes.filter((n) => !(n.parentMenuId && ids.has(n.parentMenuId) && n.parentMenuId !== n.menuId)).map(build);
}
