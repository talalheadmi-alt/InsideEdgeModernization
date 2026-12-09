/** Contracts of /api/manufacturers. Flags are "Y"/"N"; rowVersion is a base64 string sent back exactly as read. */
export type Flag = 'Y' | 'N';

export interface ManufacturerDto {
  manufId: number;
  manufName: string;
  manufShortName: string;
  manufAddr1?: string | null;
  manufAddr2?: string | null;
  manufCity?: string | null;
  manufState?: string | null;
  manufZip?: string | null;
  manufPhoneNum: string;
  manufPhoneExt?: string | null;
  manufCountry: string;
  glManufCd?: string | null;
  activeInd: Flag;
  allowCodeoffInd: Flag;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  rowVersion: string;
  /** Display field: not sortable, filterable or searchable. */
  lastUpdateUserName?: string | null;
}

export interface ManufacturerCreateRequest {
  manufName: string;
  manufShortName: string;
  manufAddr1: string | null;
  manufAddr2: string | null;
  manufCity: string | null;
  manufState: string | null;
  manufZip: string;
  manufPhoneNum: string;
  manufPhoneExt: string | null;
  manufCountry: string;
  glManufCd: string;
  activeInd: Flag;
}

export interface ManufacturerUpdateRequest extends ManufacturerCreateRequest {
  rowVersion: string;
}

export interface ManufacturerCountryLookup {
  countryCode: string;
  countryName: string;
  zipMask?: string | null;
  phoneMask?: string | null;
  stateReqInd?: Flag | null;
}

export interface ManufacturerStateLookup {
  stateCode: string;
  stateName: string;
  country: string;
}

export interface ManufacturerListQuery {
  page: number;
  pageSize: number;
  search?: string;
  /** Exact manufacturer id (the legacy "Manuf ID" search). */
  manufId?: number;
  sortBy?: string;
  desc?: boolean;
  activeOnly?: boolean;
}

/** Menu name of the screen (permission View for reads, Update for writes). */
export const MANUFACTURER_MENU = 'Manufacturer';

/** Columns the API cannot sort, filter or search (display fields). */
export const MANUFACTURER_DISPLAY_FIELDS = ['lastUpdateUserName'] as const;
