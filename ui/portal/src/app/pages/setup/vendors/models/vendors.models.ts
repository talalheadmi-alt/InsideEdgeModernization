/** Contracts of /api/vendors. Flags are "Y"/"N"; rowVersion is a base64 string sent back exactly as read. */
export type Flag = 'Y' | 'N';

/** Permission level of a legacy sub-form permission. */
export type SubFormPermission = 'Update' | 'View' | 'None';

export interface VendorDto {
  vndrId: number;
  vndrName: string;
  vndrAddr1?: string | null;
  vndrAddr2?: string | null;
  vndrCity?: string | null;
  vndrState?: string | null;
  vndrZip?: string | null;
  vndrCountry: string;
  vndrPhoneNum: string;
  vndrPhoneExt?: string | null;
  activeInd: Flag;
  termsCd: string;
  enteredDt: string;
  vndrEmail?: string | null;
  vndrOrdEmail?: string | null;
  acctngVndrCd?: string | null;
  vndrTypeCd: string;
  vndrCustId?: string | null;
  vndrWebAddr?: string | null;
  fedTaxId?: string | null;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  rowVersion: string;
  /** Display fields: not sortable, filterable or searchable. */
  vndrTypeDesc?: string | null;
  termsCdDesc?: string | null;
  lastUpdateUserName?: string | null;
}

export interface VendorCreateRequest {
  vndrName: string;
  vndrTypeCd: string;
  termsCd: string;
  vndrAddr1: string | null;
  vndrAddr2: string | null;
  vndrCity: string | null;
  vndrState: string | null;
  vndrZip: string;
  vndrCountry: string;
  vndrPhoneNum: string;
  vndrCustId: string | null;
  acctngVndrCd: string | null;
  fedTaxId: string | null;
  vndrWebAddr: string | null;
  vndrEmail: string | null;
  vndrOrdEmail: string | null;
  activeInd: Flag;
}

export interface VendorUpdateRequest extends VendorCreateRequest {
  rowVersion: string;
}

export interface VendorCodeOption {
  code: string;
  description: string;
}

export interface VendorCountryLookup {
  countryCode: string;
  countryName: string;
  zipMask?: string | null;
  phoneMask?: string | null;
  stateReqInd?: Flag | null;
}

export interface VendorStateLookup {
  stateCode: string;
  stateName: string;
  country: string;
}

/** The user's legacy sub-form permissions "Vendor Employee" and "Vendor Contact". */
export interface VendorOptions {
  employeePermission: SubFormPermission;
  contactPermission: SubFormPermission;
}

export interface VendorEmployeeMatch {
  vndrId: number;
  vndrName: string;
  empId: number;
  empLastName?: string | null;
  empFirstName?: string | null;
}

export interface VendorEmployeeDto {
  vndrId: number;
  empId: number;
  empLastName?: string | null;
  empFirstName?: string | null;
  empTypeCd?: string | null;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  lastUpdateUserName?: string | null;
  rowVersion: string;
}

/** An active consultant of type TECH or TS, with the vendor it is assigned to (if any). */
export interface VendorEmployeeCandidate {
  empId: number;
  empLastName?: string | null;
  empFirstName?: string | null;
  empTypeCd?: string | null;
  vndrId?: number | null;
}

export interface VendorContactSummary {
  contactId: number;
  contactFirstName?: string | null;
  contactLastName?: string | null;
  titleDesc?: string | null;
  vndrUserId?: string | null;
  contactTypeCd: string;
  contactTypeDesc?: string | null;
  contactEmailAddr?: string | null;
  contactEmailAddrExternal?: string | null;
  primaryPhone?: string | null;
  activeInd: Flag;
}

export interface VendorContactPhoneDto {
  contactPhoneNumId: number;
  contactPhoneTypeInd: string;
  contactPhoneNum: string;
  contactPhoneExt?: string | null;
  rowVersion: string;
}

export interface VendorContactDto {
  contactId: number;
  vndrId: number;
  contactFirstName?: string | null;
  contactLastName?: string | null;
  contactTypeCd: string;
  titleDesc?: string | null;
  vndrUserId?: string | null;
  contactEmailAddr?: string | null;
  contactEmailAddrExternal?: string | null;
  contactAddr1?: string | null;
  contactAddr2?: string | null;
  contactCity?: string | null;
  contactState?: string | null;
  contactZip?: string | null;
  contactCountry: string;
  activeInd: Flag;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  lastUpdateUserName?: string | null;
  rowVersion: string;
  phones: VendorContactPhoneDto[];
}

export interface VendorContactPhoneRequest {
  contactPhoneNumId: number;
  contactPhoneTypeInd: string;
  contactPhoneNum: string;
  contactPhoneExt: string | null;
  rowVersion: string | null;
}

export interface VendorContactSaveRequest {
  contactFirstName: string;
  contactLastName: string;
  contactTypeCd: string;
  titleDesc: string | null;
  vndrUserId: string | null;
  contactEmailAddr: string | null;
  contactEmailAddrExternal: string | null;
  contactAddr1: string | null;
  contactAddr2: string | null;
  contactCity: string | null;
  contactState: string | null;
  contactZip: string | null;
  contactCountry: string;
  activeInd: Flag;
  rowVersion: string | null;
  phones: VendorContactPhoneRequest[];
}

export interface VendorListQuery {
  page: number;
  pageSize: number;
  search?: string;
  /** Exact vendor id (the legacy "Vendor ID" search). */
  vndrId?: number;
  sortBy?: string;
  desc?: boolean;
  activeOnly?: boolean;
}

/** Menu name of the screen (permission View for reads, Update for writes). */
export const VENDOR_MENU = 'Vendor';

/** Vendor type "Product Only": no Vendor Employee button. */
export const PRODUCT_ONLY_TYPE = 'P';

/** Columns the API cannot sort, filter or search (display fields). */
export const VENDOR_DISPLAY_FIELDS = ['vndrTypeDesc', 'termsCdDesc', 'lastUpdateUserName'] as const;

/** Phone types of a vendor contact (PHONETYPESITE of the legacy BusinessData.xml). */
export const CONTACT_PHONE_TYPES: readonly { value: string; label: string }[] = [
  { value: 'P', label: 'PRIMARY' },
  { value: 'P2', label: 'PRIMARY2' },
  { value: 'F', label: 'FAX' },
];
