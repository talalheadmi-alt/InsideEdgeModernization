/** Contracts of /api/zip-code-assignment (legacy menu "Technician Area Assignment"). rowVersion is a base64 string sent back exactly as read. */

/** Menu name of the screen (permission View for reads, Update for writes). */
export const ZIP_CODE_ASSIGNMENT_MENU = 'Technician Area Assignment';

/** The legacy Country combo: USA and Canada. */
export type ZipCountry = 'US' | 'CA';

/** The legacy Options combo (drdOptions); '' is its empty first entry (show the assigned zip codes). */
export type ZipAction = '' | 'assign' | 'reassign' | 'eraseAll' | 'erasePortion';

/** The legacy Assignment Option combo; the captions depend on the country (By State / By Province, By City / By Municipality). */
export type ZipAssignOption = 'state' | 'areaCode' | 'county' | 'city' | 'zipCodeBlock';

/** The columns the grids sort by on the server. */
export type ZipSortKey = 'zip' | 'zone' | 'fips' | 'county' | 'city' | 'state' | 'areaCode' | 'employeeId' | 'employeeName';

export interface TechnicianOption {
  employeeId: number;
  employeeName: string;
  state?: string | null;
  zone?: number | null;
}

export interface StateOption {
  stateCode: string;
  stateName: string;
  country: string;
}

export interface ZipCodeFilter {
  country: ZipCountry;
  option?: ZipAssignOption;
  states?: string[];
  areaCodes?: string[];
  counties?: string[];
  cities?: string[];
  zipFrom?: string;
  zipThru?: string;
}

export interface AssignedZipCode {
  zip: string;
  state: string;
  fips?: string | null;
  county?: string | null;
  city?: string | null;
  areaCode?: string | null;
  zone?: number | null;
  lastUpdateUserId: number;
  lastUpdateDate: string;
  rowVersion: string;
}

export interface ZipCodeCandidate {
  zip: string;
  state: string;
  fips?: string | null;
  county?: string | null;
  city?: string | null;
  areaCode?: string | null;
  zone?: number | null;
  employeeId?: number | null;
  employeeName?: string | null;
}

export interface UnassignedZipCode {
  zip: string;
  state: string;
  fips?: string | null;
  zone?: number | null;
  areaCode?: string | null;
}

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface GridQuery {
  sort?: ZipSortKey;
  descending?: boolean;
  page: number;
  pageSize: number;
}

export interface SearchZipCodesRequest extends GridQuery {
  filter: ZipCodeFilter;
}

/** A ticked row of the Retrieve grid: the zip code and the employee it showed (none when unassigned). */
export interface ZipCodeSelection {
  zip: string;
  state: string;
  fips?: string | null;
  employeeId?: number | null;
}

export interface AssignZipCodesRequest {
  filter: ZipCodeFilter;
  selectAll: boolean;
  zipCodes?: ZipCodeSelection[];
}

export interface ReassignZipCodesRequest {
  newEmployeeId: number;
  rowVersion: string;
}

export interface EraseZipCodesRequest {
  entireAssignment: boolean;
  filter: ZipCodeFilter;
}

export interface ZipAssignmentSaveResult {
  added: number;
  moved: number;
  removed: number;
}

/** The Column values of the Unassigned Zip Code filter; 'all' is "All Column". */
export type UnassignedColumn = 'all' | 'zip' | 'zone' | 'fips' | 'state' | 'areaCode' | 'city';

/** The Operator values of the Unassigned Zip Code filter. */
export type UnassignedOperator = 'eq' | 'gt' | 'lt' | 'ge' | 'le' | 'ne';

export interface UnassignedQuery {
  country: ZipCountry;
  column?: UnassignedColumn;
  operator?: UnassignedOperator;
  value?: string;
  page: number;
  pageSize: number;
}

export interface UnassignedZipCodeAssignment {
  zip: string;
  state: string;
  fips?: string | null;
  employeeId: number;
}

export interface AssignUnassignedRequest {
  country: ZipCountry;
  zipCodes: UnassignedZipCodeAssignment[];
}

/** The signed-in user's level of the Unassigned Zip popup (legacy sub-form permission btnUnasszip). */
export interface ZipAssignmentOptions {
  unassignedZipCodePermission: 'None' | 'View' | 'Update' | string;
}
