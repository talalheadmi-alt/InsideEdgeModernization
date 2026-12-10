/**
 * Contracts of /api/employees (legacy menu "Employee", form Employee\EmployeeProfile.cs). Flags are "Y"/"N"; dates are
 * server local time without an offset ("2026-12-09T00:00:00"); rowVersion is a base64 string sent back exactly as read.
 */
export type Flag = 'Y' | 'N';

/** Level of a legacy field-level permission (operation). */
export type SubFormPermission = 'Update' | 'View' | 'None';

/** Menu name of the screen (permission View for reads, Update for writes). */
export const EMPLOYEE_MENU = 'Employee';

/** The legacy "Search by" choices of the employee search control. */
export type EmployeeSearchBy = 'employeeId' | 'firstName' | 'lastName' | 'lanId';

export const EMPLOYEE_SEARCH_BY: readonly { value: EmployeeSearchBy; label: string }[] = [
  { value: 'employeeId', label: 'Employee ID' },
  { value: 'firstName', label: 'Employee First Name' },
  { value: 'lastName', label: 'Employee Last Name' },
  { value: 'lanId', label: 'Employee LAN ID' },
];

/** One row of the employee search (legacy Employee_Search). */
export interface EmployeeListItem {
  employeeId: number;
  lastName: string;
  firstName: string;
  employeeTypeCode?: string | null;
  employeeTypeDescription?: string | null;
  employmentTypeDescription?: string | null;
  departmentDescription?: string | null;
  titleDescription?: string | null;
  officeDescription?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  lanId?: string | null;
  email?: string | null;
  activeIndicator: string;
  consultantIndicator: string;
  hireDate?: string | null;
  termDate?: string | null;
  reportsToName?: string | null;
  warehouseId?: number | null;
}

export interface EmployeeListQuery {
  page: number;
  pageSize: number;
  employeeId?: number;
  lastName?: string;
  firstName?: string;
  lanId?: string;
  activeOnly?: boolean;
  sortBy?: string;
  desc?: boolean;
}

/** One employee as the legacy form shows it (no password or SSN). */
export interface EmployeeDto {
  employeeId: number;
  lastName: string;
  firstName: string;
  employeeTypeCode?: string | null;
  employeeTypeDescription?: string | null;
  employmentTypeCode?: string | null;
  employmentTypeDescription?: string | null;
  titleCode?: string | null;
  titleDescription?: string | null;
  departmentId?: string | null;
  departmentDescription?: string | null;
  reportsTo?: number | null;
  reportsToName?: string | null;
  officeCode?: string | null;
  officeDescription?: string | null;
  /** employee.zone, the legacy "Region". */
  region?: number | null;
  dispatchZone?: number | null;
  company?: string | null;
  address1?: string | null;
  address2?: string | null;
  city?: string | null;
  state?: string | null;
  zip?: string | null;
  country?: string | null;
  email?: string | null;
  payrollEmail?: string | null;
  lanId?: string | null;
  payrollId?: string | null;
  hireDate?: string | null;
  termDate?: string | null;
  activeIndicator: string;
  consultantIndicator: string;
  shipToHoldIndicator: string;
  /** The legacy "ARS Valid?" (display only). */
  arsValidIndicator?: string | null;
  comments?: string | null;
  gpsSourceCode?: string | null;
  gpsSourceDescription?: string | null;
  truckId?: number | null;
  /** The legacy "Assigned Truck". */
  assignedTruckNumber?: number | null;
  truckActiveIndicator?: string | null;
  truckGpsEnabled?: boolean | null;
  warehouseId?: number | null;
  lastUpdateUserId: number;
  lastUpdateDate: string;
  lastUpdateUserName?: string | null;
  rowVersion: string;
}

/** The fields a save sends (create and update share them). */
export interface EmployeeSaveRequest {
  lastName: string;
  firstName: string;
  employeeTypeCode: string;
  employmentTypeCode: string;
  titleCode: string | null;
  departmentId: string | null;
  reportsTo: number | null;
  officeCode: string;
  region: number | null;
  dispatchZone: number | null;
  company: string | null;
  address1: string | null;
  address2: string | null;
  city: string | null;
  state: string | null;
  zip: string | null;
  country: string;
  email: string | null;
  payrollEmail: string | null;
  lanId: string | null;
  payrollId: string | null;
  hireDate: string | null;
  termDate: string | null;
  activeIndicator: Flag;
  consultantIndicator: Flag;
  comments: string | null;
  gpsSourceCode: string;
}

export interface CreateEmployeeRequest extends EmployeeSaveRequest {
  /** "Ship to Hold?" can be set only on a new employee. */
  shipToHoldIndicator: Flag;
  /** True once the user confirmed that an employee with the same name is a different person (legacy 10006). */
  allowSameName: boolean;
}

export interface UpdateEmployeeRequest extends EmployeeSaveRequest {
  /** Required when the employee type, hire date, term date, consultant, active or employment type changes. */
  reasonCode: string | null;
  reasonComments: string | null;
  rowVersion: string;
}

/** A new employee with what the legacy screen reported after the save. */
export interface EmployeeCreated {
  employee: EmployeeDto;
  warehouseId?: number | null;
  passwordEmailedTo?: string | null;
  passwordNotice?: string | null;
}

export interface EmployeeCodeOption {
  code: string;
  description: string;
}

/** An active employee type; Y makes Region or Dispatch Zone required. */
export interface EmployeeTypeLookup {
  code: string;
  description: string;
  zoneRequiredIndicator: string;
  dispatchZoneRequiredIndicator: string;
}

/** An active employment type: consultant_ind, employment_type_ind (ALL, TECH or OFFICE) and payroll_email_ind. */
export interface EmploymentTypeLookup {
  code: string;
  description: string;
  consultantIndicator: string;
  employmentTypeIndicator?: string | null;
  payrollEmailIndicator: string;
}

export interface EmployeeReasonOption {
  code: string;
  description: string;
  commentsRequiredIndicator: string;
}

export interface EmployeeReportsToOption {
  employeeId: number;
  name: string;
  employeeTypeDescription?: string | null;
}

export interface EmployeeRegionOption {
  region: number;
  description: string;
}

export interface EmployeeDispatchZoneOption {
  dispatchZone: number;
  description: string;
}

export interface EmployeeCountryLookup {
  countryCode: string;
  countryName: string;
  zipMask?: string | null;
  phoneMask?: string | null;
  stateReqInd?: Flag | null;
}

export interface EmployeeStateLookup {
  stateCode: string;
  stateName: string;
  country: string;
}

/** The user's legacy field-level permission of the address fields (operation empAddressControl). */
export interface EmployeeOptions {
  addressPermission: SubFormPermission;
}

/** One change of an employee (emp_chg, legacy View Employee History). */
export interface EmployeeHistoryEntry {
  employeeId: number;
  lastChangedDate: string;
  oldEmployeeType?: string | null;
  newEmployeeType?: string | null;
  reason?: string | null;
  oldHireDate?: string | null;
  newHireDate?: string | null;
  oldTermDate?: string | null;
  newTermDate?: string | null;
  oldConsultantIndicator?: string | null;
  newConsultantIndicator?: string | null;
  lastUpdateUserName?: string | null;
  lastUpdateDate: string;
  comments?: string | null;
  oldEmploymentType?: string | null;
  newEmploymentType?: string | null;
  oldActiveIndicator?: string | null;
  newActiveIndicator?: string | null;
}

/** A skill of the employee (legacy Skill Codes tab). */
export interface EmployeeSkill {
  skillCode: string;
  skillDescription: string;
  skillActiveIndicator?: string | null;
  proficiency: number;
  lastUpdateUserId: number;
  lastUpdateDate: string;
  rowVersion: string;
}

export interface EmployeeSkillOption {
  code: string;
  description: string;
  activeIndicator: string;
}

export interface SkillProficiencyOption {
  value: number;
  label: string;
}

export interface SaveEmployeeSkillRequest {
  skillCode: string;
  proficiency: number;
  rowVersion?: string | null;
}

/** A corporate credit card of the employee (legacy Credit Cards tab). */
export interface EmployeeCreditCard {
  creditCardTypeCode: string;
  creditCardDescription: string;
  creditCardNumber: string;
  expireDate: string;
  lastUpdateUserId: number;
  lastUpdateDate: string;
  rowVersion: string;
}

export interface CreateEmployeeCreditCardRequest {
  creditCardTypeCode: string;
  creditCardNumber: string;
  expireDate: string;
}

export interface UpdateEmployeeCreditCardRequest {
  creditCardNumber: string;
  expireDate: string;
  rowVersion: string;
}

export interface EmployeeResetPasswordResult {
  employeeId: number;
  emailAddress: string;
}

/** The sortable columns of the list (the API's EmployeeListSort keys). */
export const EMPLOYEE_SORT_KEYS = [
  'employeeId',
  'lastName',
  'firstName',
  'employeeTypeDescription',
  'employmentTypeDescription',
  'departmentDescription',
  'titleDescription',
  'officeDescription',
  'city',
  'state',
  'lanId',
  'email',
  'activeIndicator',
  'hireDate',
  'termDate',
] as const;

/** Conflict code of a new employee whose name exists (legacy message 10006). */
export const SAME_NAME_CODE = 'employee.same_name';

/** What the tab popups (Phone Numbers, Skill Codes, Credit Cards, View History) get. */
export interface EmployeeTabDialogData {
  employeeId: number;
  /** "{id} - {Last}, {First}". */
  name: string;
  /** The user has Update on the "Employee" menu. */
  canUpdate: boolean;
}
