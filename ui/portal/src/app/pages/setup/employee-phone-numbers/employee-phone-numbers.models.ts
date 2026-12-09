/** Contracts of /api/employee-phone-numbers (legacy EmpPhone). rowVersion is a base64 string sent back exactly as read. */

/** Menu name of the screen (permission View for reads, Update for writes). */
export const EMPLOYEE_PHONE_MENU = 'EmpPhone';

/** Legacy "Search by" values. */
export type EmployeeSearchMode = 'id' | 'lastName' | 'all';

export interface EmployeePhoneEmployee {
  employeeId: number;
  lastName: string;
  firstName: string;
  city?: string | null;
  state?: string | null;
  zip?: string | null;
  country?: string | null;
  officeCode?: string | null;
  region?: number | null;
  consultantIndicator: string;
  activeIndicator: string;
  employeeTypes: string;
  /** The phone mask of the employee's country, for example "(000) 000-0000". */
  phoneMask?: string | null;
  usTerritoryIndicator?: string | null;
}

export interface EmployeePhone {
  phoneId: number;
  employeeId: number;
  typeCode: string;
  typeDescription: string;
  number: string;
  extension?: string | null;
  carrierId?: number | null;
  carrierName?: string | null;
  priority?: number | null;
  lastUpdateUserId: number;
  lastUpdateDate: string;
  rowVersion: string;
}

export interface EmployeePhones {
  employee: EmployeePhoneEmployee;
  phones: EmployeePhone[];
}

export interface EmployeePhoneRequest {
  typeCode: string;
  number: string;
  extension: string | null;
  carrierId: number | null;
  priority: number | null;
}

export interface UpdateEmployeePhoneRequest extends EmployeePhoneRequest {
  rowVersion: string;
}

export interface EmployeeSearchResult {
  employeeId: number;
  lastName: string;
  firstName: string;
  employeeTypeDescription?: string | null;
  activeIndicator: string;
  regionDescription?: string | null;
}

export interface EmployeeTypeLookup {
  code: string;
  description: string;
}

export interface RegionLookup {
  region: number;
  description: string;
}

export interface PhoneTypeLookup {
  code: string;
  description: string;
}

export interface CarrierLookup {
  carrierId: number;
  carrierName: string;
  textMessageAddress?: string | null;
}

export interface EmployeeListQuery {
  page: number;
  pageSize: number;
  employeeId?: number;
  employeeType?: string;
  region?: number;
  activeOnly?: boolean;
}

export interface PagedEmployees {
  items: EmployeePhoneEmployee[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}
