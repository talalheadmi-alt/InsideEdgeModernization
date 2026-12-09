/** Contracts of /api/employee-skill-assignment (legacy Employee Skill Assignment). rowVersion is a base64 string sent back exactly as read. */

/** Menu name of the screen (permission View for reads, Update for writes). */
export const EMPLOYEE_SKILL_ASSIGNMENT_MENU = 'Employee Skill Assignment';

/** Legacy "Search by" values. */
export type SkillSearchMode = 'id' | 'lastName' | 'all';

export interface EmployeeSkillAssignment {
  employeeId: number;
  employeeName: string;
  regionDescription?: string | null;
  titleDescription?: string | null;
  employeeTypeCode?: string | null;
  city?: string | null;
  state?: string | null;
  zip?: string | null;
  consultantIndicator?: string | null;
  phone?: string | null;
  phoneMask?: string | null;
  skillCode: string;
  skillDescription: string;
  skillActiveIndicator?: string | null;
  proficiency: number;
  dispatchZoneDescription?: string | null;
  startDate?: string | null;
  endDate?: string | null;
  lastUpdateUserId: number;
  lastUpdateDate: string;
  rowVersion: string;
}

export interface SkillCandidate {
  employeeId: number;
  employeeName: string;
  regionDescription?: string | null;
  titleDescription?: string | null;
  employeeTypeCode?: string | null;
  city?: string | null;
  state?: string | null;
  zip?: string | null;
  consultantIndicator?: string | null;
  phone?: string | null;
  phoneMask?: string | null;
  dispatchZoneDescription?: string | null;
}

export interface PagedAssignments {
  items: EmployeeSkillAssignment[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

/** The legacy search: one employee, or active employees of a dispatch zone, region and type; optionally one skill. */
export interface SkillFilter {
  employeeId?: number;
  dispatchZone?: number;
  region?: number;
  employeeType?: string;
  skillCode?: string;
}

export interface AssignmentQuery extends SkillFilter {
  page: number;
  pageSize: number;
}

export type SkillChangeMode = 'A' | 'U' | 'D';

export interface SkillChange {
  mode: SkillChangeMode;
  employeeId: number;
  skillCode: string;
  proficiency?: number | null;
  startDate?: string | null;
  endDate?: string | null;
  rowVersion?: string | null;
}

export interface SaveSkillsRequest {
  changes: SkillChange[];
}

export interface SaveSkillsResult {
  added: number;
  updated: number;
  deleted: number;
}

export interface SkillLookup {
  code: string;
  description: string;
  activeIndicator: string;
}

export interface ProficiencyLookup {
  value: number;
  label: string;
}

export interface EmployeeTypeLookup {
  code: string;
  description: string;
}

export interface RegionLookup {
  region: number;
  description: string;
}

export interface DispatchZoneLookup {
  dispatchZone: number;
  description: string;
}

export interface EmployeeSearchResult {
  employeeId: number;
  lastName: string;
  firstName: string;
  employeeTypeDescription?: string | null;
  activeIndicator: string;
  regionDescription?: string | null;
}
