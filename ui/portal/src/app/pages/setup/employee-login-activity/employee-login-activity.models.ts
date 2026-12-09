/** Contracts of /api/employee-login-activity (legacy EmpLoginActivity). */

/** Menu name of the screen (permission View for searching, Update for resetting a password). */
export const EMPLOYEE_LOGIN_ACTIVITY_MENU = 'EmpLoginActivity';

/** The two legacy modes of the screen (radio buttons). */
export type ActivityScreenMode = 'search' | 'reset';

/** Legacy "Search by" values of the employee search. */
export type ActivityEmployeeMode = 'all' | 'id' | 'lastName';

export interface LoginActivityRow {
  activityId: number;
  employeeId: number;
  employeeName?: string | null;
  activityDate: string;
  ipAddress?: string | null;
  activity: string;
  /** The comment of the activity, for example why a login failed (the legacy "Activity Error" column). */
  activityError?: string | null;
  lastUpdateUserName?: string | null;
  lastUpdateUserId: number;
  lastUpdateDate: string;
}

export interface PagedLoginActivity {
  items: LoginActivityRow[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface LoginActivityQuery {
  page: number;
  pageSize: number;
  employeeId?: number;
  activityType?: string;
  /** "yyyy-MM-dd" */
  startDate?: string;
  /** "yyyy-MM-dd" */
  endDate?: string;
}

export interface LoginActivityEmployee {
  employeeId: number;
  employeeName: string;
  emailAddress?: string | null;
  activeIndicator: string;
  lastUpdateDate: string;
  lastUpdateUserId: number;
  lastUpdateUserName?: string | null;
}

/** The temporary password is never returned: only where it was mailed. */
export interface ResetPasswordResult {
  employeeId: number;
  emailAddress: string;
}

export interface ActivityTypeLookup {
  code: string;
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
