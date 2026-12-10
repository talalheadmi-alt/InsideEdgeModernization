/** Legacy menu_name of Maintain > Employees > Employee Sales Quota (the permission key). */
export const EMPLOYEE_SALES_QUOTA_MENU = 'EmpSalesCommission';

/** A (Comm on Account), T (Comm on Total Account, hidden on the legacy form) or N (Comm not Paid). */
export type CommissionPayableIndicator = 'A' | 'T' | 'N';

/** One match of the legacy "Employee Last Name" search. */
export interface EmployeeSearchResult {
  employeeId: number;
  lastName: string;
  firstName: string;
  employeeTypeDescription: string | null;
  activeIndicator: string;
  regionDescription?: string | null;
}

/** The employee: its name, type, active flag and Sales Commission Payable indicator (saved on dbo.employee). */
export interface SalesQuotaEmployee {
  employeeId: number;
  lastName: string;
  firstName: string;
  employeeTypeDescription: string | null;
  activeIndicator: string;
  commissionPayableIndicator: string;
  lastUpdateUserId: number;
  lastUpdateUserName: string | null;
  lastUpdateDate: string;
  rowVersion: string;
}

/** A saved quota row (dbo.emp_quota_setup). Dates are "yyyy-MM-ddT00:00:00". */
export interface SalesQuotaRow {
  effectiveDate: string;
  quotaAmount: number;
  lastUpdateUserId: number;
  lastUpdateDate: string;
  rowVersion: string;
}

/** A saved quota percentage row (dbo.emp_quota_percentages). */
export interface QuotaPercentageRow {
  minimumPercentage: number;
  maximumPercentage: number;
  dollarsPerPercentagePoint: number;
  effectiveDate: string | null;
  lastUpdateUserId: number;
  lastUpdateDate: string;
  rowVersion: string;
}

/** A default quota percentage (employee 0) that the percentages Add copies. */
export interface DefaultQuotaPercentage {
  minimumPercentage: number;
  maximumPercentage: number;
  dollarsPerPercentagePoint: number;
  effectiveDate: string;
}

/** The screen of one employee as the API returns it. */
export interface EmployeeSalesQuota {
  employee: SalesQuotaEmployee;
  quotas: SalesQuotaRow[];
  percentages: QuotaPercentageRow[];
  /** The first day of the current month on the server: the legacy default Effective Date. */
  currentMonthStart: string;
}

/** The key of a quota percentage row: minimum, maximum and dollars per percentage point. */
export interface QuotaPercentageKey {
  minimumPercentage: number;
  maximumPercentage: number;
  dollarsPerPercentagePoint: number;
}

export interface SaveSalesQuotaRow {
  originalEffectiveDate: string | null;
  rowVersion: string | null;
  effectiveDate: string;
  quotaAmount: number;
}

export interface SaveQuotaPercentageRow {
  original: QuotaPercentageKey | null;
  rowVersion: string | null;
  minimumPercentage: number;
  maximumPercentage: number;
  dollarsPerPercentagePoint: number;
  effectiveDate: string;
}

/** The legacy Save: the indicator and every row of both grids. */
export interface SaveEmployeeSalesQuotaRequest {
  commissionPayableIndicator: string;
  employeeRowVersion: string | null;
  quotas: SaveSalesQuotaRow[];
  percentages: SaveQuotaPercentageRow[];
}

/** A row of the quota grid on the page: the values shown and, for a saved row, the row as it was read. */
export interface QuotaRowState {
  key: string;
  effectiveDate: string;
  quotaAmount: number;
  saved: SalesQuotaRow | null;
}

/** A row of the quota percentages grid on the page. */
export interface PercentageRowState {
  key: string;
  minimumPercentage: number;
  maximumPercentage: number;
  dollarsPerPercentagePoint: number;
  effectiveDate: string;
  saved: QuotaPercentageRow | null;
}

/** The values a quota row dialog returns. */
export interface QuotaValues {
  effectiveDate: string;
  quotaAmount: number;
}

/** The values a quota percentage row dialog returns. */
export interface PercentageValues {
  minimumPercentage: number;
  maximumPercentage: number;
  dollarsPerPercentagePoint: number;
  effectiveDate: string;
}
