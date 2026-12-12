/** Legacy menu_name of Utilities > Calculate Sales Commission. */
export const SALES_COMMISSION_MENU = 'UtilSalesCommission';

/** The legacy "Search By" choices. */
export type CommissionEmployeeMode = 'id' | 'lastName' | 'all';

export interface CommissionEmployee {
  employeeId: number;
  name: string;
  employeeTypeCode: string | null;
  commissionPayableIndicator: string | null;
}

export interface CommissionEmployeeMatch {
  employeeId: number;
  lastName: string;
  firstName: string;
  employeeTypeDescription: string | null;
  activeIndicator: string;
  regionDescription: string | null;
}

export interface CommissionRange {
  year: number;
  fromMonth: number;
  toMonth: number;
}

export interface RunCommissionRequest {
  employeeId: number | null;
  year: number;
  month: number;
}

export interface CommissionRow {
  employeeId: number;
  employeeName: string | null;
  year: number;
  month: number;
  productRevenue: number;
  productQuotaValue: number;
  productCost: number;
  smartNetRevenue: number;
  smartNetCost: number;
  serviceRevenue: number;
  contractRevenue: number;
  commissionEarned: number;
}

export interface RunCommissionResult {
  range: CommissionRange;
  rows: CommissionRow[];
  skippedEmployees: number[];
}
