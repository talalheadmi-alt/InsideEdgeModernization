/** Contracts of /api/trucks. Flags are "Y"/"N"; rowVersion is a base64 string sent back exactly as read. */
export type Flag = 'Y' | 'N';

/** Permission level of a legacy sub-form permission. */
export type SubFormPermission = 'Update' | 'View' | 'None';

/** The legacy "Search By" modes of the Trucks screen. */
export type TruckSearchBy = 'employeeId' | 'employeeLastName' | 'truckNumber' | 'vin';

export interface TruckDto {
  truckId: number;
  assignedTruckNumber?: number | null;
  vin?: string | null;
  keyNumber?: string | null;
  year?: number | null;
  make?: string | null;
  model?: string | null;
  capNumber?: number | null;
  licensePlateNumber?: string | null;
  registrationNumber?: string | null;
  registrationExpireDate?: string | null;
  mileage?: number | null;
  condition?: string | null;
  acIndicator: string;
  comments?: string | null;
  activeIndicator: string;
  wexCardNumber?: string | null;
  gpsEnabled: boolean;
  assignedEmployeeId?: number | null;
  assignedEmployeeLastName?: string | null;
  assignedEmployeeFirstName?: string | null;
  assignedEmployeeActiveIndicator?: string | null;
  lastUpdateUserId: number;
  lastUpdateDate: string;
  lastUpdateUserName?: string | null;
  rowVersion: string;
}

/** The fields a new truck and a truck update share. */
export interface TruckSaveRequest {
  vin: string;
  keyNumber: string | null;
  year: number | null;
  make: string | null;
  model: string | null;
  capNumber: number | null;
  licensePlateNumber: string | null;
  registrationNumber: string | null;
  registrationExpireDate: string | null;
  mileage: number;
  condition: string | null;
  wexCardNumber: string | null;
  acIndicator: Flag;
  activeIndicator: Flag;
  gpsEnabled: boolean;
  comments: string | null;
  /** Null leaves the truck unassigned (legacy "Unassign Employee"). */
  assignedEmployeeId: number | null;
}

export interface TruckCreateRequest extends TruckSaveRequest {
  assignedTruckNumber: number;
}

export interface TruckUpdateRequest extends TruckSaveRequest {
  rowVersion: string;
}

export interface TruckListQuery {
  page: number;
  pageSize: number;
  searchBy?: TruckSearchBy;
  search?: string;
  sortBy?: string;
  desc?: boolean;
  activeOnly?: boolean;
}

/** An employee of the Assigned To, Driver and Approved By dropdowns, with the truck the employee has. */
export interface TruckEmployeeOption {
  employeeId: number;
  lastName?: string | null;
  firstName?: string | null;
  employeeTypeCode?: string | null;
  state?: string | null;
  activeIndicator: string;
  truckId?: number | null;
  assignedTruckNumber?: number | null;
  vin?: string | null;
}

/** One row of the Truck History popup (truck_chg). */
export interface TruckHistoryDto {
  truckId: number;
  assignDate: string;
  fromEmployeeId?: number | null;
  fromEmployeeName?: string | null;
  toEmployeeId?: number | null;
  toEmployeeName?: string | null;
  lastUpdateUserId: number;
  lastUpdateUserName?: string | null;
  lastUpdateDate: string;
}

/** One record of the Truck Maintenance popup. maintenanceDate is the key (the date plus the server time of the save). */
export interface TruckMaintenanceDto {
  truckId: number;
  maintenanceDate: string;
  mileage?: number | null;
  servicedBy?: string | null;
  maintenanceAmount: number;
  purchaseOrderNumber?: string | null;
  comments?: string | null;
  driverEmployeeId?: number | null;
  driverName?: string | null;
  approvedByEmployeeId?: number | null;
  approvedByName?: string | null;
  lastUpdateUserId: number;
  lastUpdateDate: string;
  lastUpdateUserName?: string | null;
  rowVersion: string;
}

export interface TruckMaintenanceSaveRequest {
  maintenanceDate: string;
  mileage: number | null;
  servicedBy: string | null;
  maintenanceAmount: number;
  purchaseOrderNumber: string | null;
  comments: string | null;
  driverEmployeeId: number | null;
  approvedByEmployeeId: number | null;
  rowVersion: string | null;
}

/** The user's legacy sub-form permission "TruckMaintain". */
export interface TruckOptions {
  maintenancePermission: SubFormPermission;
}

/** Menu name of the screen (permission View for reads, Update for writes). */
export const TRUCK_MENU = 'Trucks';

/** The legacy Search By modes in their legacy order; Employee ID is the default. */
export const TRUCK_SEARCH_MODES: readonly { value: TruckSearchBy; label: string; numeric: boolean; maxLength: number }[] = [
  { value: 'employeeId', label: 'Employee ID', numeric: true, maxLength: 5 },
  { value: 'employeeLastName', label: 'Employee Last Name', numeric: false, maxLength: 30 },
  { value: 'truckNumber', label: 'Assigned Truck Num', numeric: true, maxLength: 5 },
  { value: 'vin', label: 'VIN', numeric: false, maxLength: 30 },
];

export const DEFAULT_TRUCK_SEARCH: TruckSearchBy = 'employeeId';
