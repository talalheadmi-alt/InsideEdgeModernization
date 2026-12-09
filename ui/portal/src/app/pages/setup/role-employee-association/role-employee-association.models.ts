/** Contracts of /api/role-employee-association (legacy menu "Role Employee Association", role_emp). */
export interface RoleOption {
  roleId: number;
  roleName: string;
  roleDesc?: string | null;
  activeInd: 'Y' | 'N';
}

export interface RoleEmployee {
  employeeId: number;
  firstName?: string | null;
  lastName?: string | null;
  employeeTypeCode?: string | null;
  employeeTitleCode?: string | null;
  activeIndicator?: string | null;
}

export interface RoleEmployees {
  roleId: number;
  roleName: string;
  /** Every employee in the role. */
  members: RoleEmployee[];
  /** Active employees not in the role (of the chosen type or title). */
  available: RoleEmployee[];
}

/** The legacy "Filter By" choices; '' is no filter. */
export type RoleEmployeeFilterBy = '' | 'type' | 'title';

export interface CodeOption {
  code: string;
  description: string;
}

export interface SaveRoleEmployeesRequest {
  add: number[];
  remove: number[];
}

export interface SaveRoleEmployeesResult {
  added: number;
  removed: number;
}

/** Legacy menu name of the screen (View for reads, Update for writes). */
export const ROLE_EMPLOYEE_ASSOCIATION_MENU = 'Role Employee Association';

/** The legacy list text "Id--First Last--Type--Title". */
export function employeeLabel(employee: RoleEmployee): string {
  const name = [employee.firstName, employee.lastName].filter(Boolean).join(' ');
  return `${employee.employeeId}--${name}--${employee.employeeTypeCode ?? ''}--${employee.employeeTitleCode ?? ''}`;
}
