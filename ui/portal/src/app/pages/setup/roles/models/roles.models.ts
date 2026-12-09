/** Contracts of /api/roles (legacy Role Master, dbo.role). Flags are "Y"/"N"; rowVersion is base64, sent back as read. */
export type Flag = 'Y' | 'N';

export interface RoleDto {
  roleId: number;
  roleName: string;
  roleDesc?: string | null;
  comments?: string | null;
  activeInd: Flag;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  lastUpdateUserName?: string | null;
  rowVersion: string;
  /** Employees assigned to the role; a delete removes their assignments too. */
  employeeCount: number;
}

export interface RoleCreateRequest {
  roleName: string;
  roleDesc: string | null;
  comments: string | null;
  activeInd: Flag;
}

export interface RoleUpdateRequest extends RoleCreateRequest {
  rowVersion: string;
}

/** Legacy menu name of the screen (View for reads, Update for writes). */
export const ROLE_MASTER_MENU = 'Role Master';

/** Field lengths of dbo.role (the legacy description box allowed 150, the column holds 100). */
export const ROLE_NAME_MAX = 50;
export const ROLE_DESC_MAX = 100;
export const ROLE_COMMENTS_MAX = 1000;
