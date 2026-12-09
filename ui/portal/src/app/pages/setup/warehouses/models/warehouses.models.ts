/** Contracts of /api/warehouses. Flags are "Y"/"N"; rowVersion is a base64 string sent back exactly as read. */
export type Flag = 'Y' | 'N';

export interface WarehouseDto {
  whseId: number;
  whseLocation: string;
  whseDesc: string;
  whseAddr1?: string | null;
  whseAddr2?: string | null;
  whseCity?: string | null;
  whseState?: string | null;
  whseZip?: string | null;
  whsePhoneNum: string;
  whseCountry: string;
  activeInd: Flag;
  parentWhseId?: number | null;
  testroomInd: Flag;
  empId?: number | null;
  depotInd: Flag;
  comments?: string | null;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  rowVersion: string;
  /** Display fields: not sortable, filterable or searchable. */
  employeeName?: string | null;
  parentWhseDesc?: string | null;
  lastUpdateUserName: string;
}

export interface WarehouseCreateRequest {
  whseLocation: string;
  whseDesc: string;
  whseAddr1: string | null;
  whseAddr2: string | null;
  whseCity: string | null;
  whseState: string | null;
  whseZip: string;
  whsePhoneNum: string;
  whseCountry: string;
  comments: string | null;
  parentWhseId: number | null;
  empId: number | null;
  activeInd: Flag;
  testroomInd: Flag;
  depotInd: Flag;
}

export interface WarehouseUpdateRequest extends WarehouseCreateRequest {
  rowVersion: string;
}

export interface SubWarehouseDto {
  whseId: number;
  whseDesc: string;
  testroomInd: Flag | null;
  whsePhoneNum: string | null;
}

export interface ParentWarehouseLookup {
  whseId: number;
  whseDesc: string;
  whseAddr1?: string | null;
  whseCity?: string | null;
  whseState?: string | null;
  whseZip?: string | null;
}

export interface EmployeeLookup {
  empId: number;
  /** "Last, First" */
  empName: string;
  empTypeCd: string;
  activeInd: Flag;
}

export interface CountryLookup {
  countryCode: string;
  countryName: string;
  zipMask?: string | null;
  phoneMask?: string | null;
  stateReqInd?: Flag | null;
}

export interface StateLookup {
  stateCode: string;
  stateName: string;
  country: string;
}

export interface WarehouseListQuery {
  page: number;
  pageSize: number;
  search?: string;
  sortBy?: string;
  desc?: boolean;
  activeOnly?: boolean;
}

/** Menu name of the warehouse screen (permission View for reads, Update for writes). */
export const WAREHOUSE_MENU = 'Warehouse';

/** Columns the API cannot sort, filter or search (display fields). */
export const WAREHOUSE_DISPLAY_FIELDS = ['employeeName', 'parentWhseDesc', 'lastUpdateUserName'] as const;
