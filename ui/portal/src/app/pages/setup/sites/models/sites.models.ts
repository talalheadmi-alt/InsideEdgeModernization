/** Contracts of /api/sites. Flags are "Y"/"N"; rowVersion is a base64 string sent back exactly as read. */
export type Flag = 'Y' | 'N';

/** Permission level of the screen or of a legacy sub-form permission. */
export type SubFormPermission = 'Update' | 'View' | 'None';

/** The "Search By" options of the legacy Search Site bar (searchSite.ColumnsForSearchByCombo). */
export type SiteSearchMode =
  | 'siteId'
  | 'assignedClient'
  | 'locationCode'
  | 'siteCode'
  | 'siteCountry'
  | 'siteName'
  | 'sitePhone'
  | 'siteZip'
  | 'storeNumber';

export interface SiteSearchOption {
  value: SiteSearchMode;
  label: string;
  /** Legacy SearchDetails: the fewest characters a search needs. */
  minLength: number;
  /** Legacy txtSearch.MaxLength. */
  maxLength: number;
  /** The value is picked from the Cherwell clients or from the countries that have sites. */
  picker?: 'client' | 'country';
  /** Legacy RemoveSpecialChar(Numeric): the box keeps digits only. */
  digitsOnly?: boolean;
}

/** In the legacy order; Site ID is the default. */
export const SITE_SEARCH_OPTIONS: readonly SiteSearchOption[] = [
  { value: 'siteId', label: 'Site ID', minLength: 1, maxLength: 10, digitsOnly: true },
  { value: 'assignedClient', label: 'Assigned Client', minLength: 2, maxLength: 40, picker: 'client' },
  { value: 'locationCode', label: 'Location Code', minLength: 2, maxLength: 50 },
  { value: 'siteCode', label: 'Site Code', minLength: 2, maxLength: 20 },
  { value: 'siteCountry', label: 'Site Country', minLength: 2, maxLength: 3, picker: 'country' },
  { value: 'siteName', label: 'Site Name', minLength: 2, maxLength: 50 },
  { value: 'sitePhone', label: 'Site Phone #', minLength: 1, maxLength: 10, digitsOnly: true },
  { value: 'siteZip', label: 'Site Zip Code', minLength: 2, maxLength: 10 },
  { value: 'storeNumber', label: 'Store Number', minLength: 1, maxLength: 15 },
];

export const DEFAULT_SEARCH_MODE: SiteSearchMode = 'siteId';

/** A site of the search results (legacy SearchPopUp columns). */
export interface SiteSummaryDto {
  siteId: number;
  siteName: string;
  siteAddr1?: string | null;
  siteAddr2?: string | null;
  siteCity?: string | null;
  siteState?: string | null;
  siteZip?: string | null;
  siteCountry: string;
  countryName?: string | null;
  sitePhoneNum?: string | null;
  storeNum?: string | null;
  custSiteCd?: string | null;
  clientUid?: string | null;
  caLocationCd?: string | null;
  activeInd: string;
  siteLockedInd: string;
  zipMask?: string | null;
  phoneMask?: string | null;
}

/** One site with the display values of the legacy form. */
export interface SiteDto {
  siteId: number;
  siteName: string;
  siteAddr1?: string | null;
  siteAddr2?: string | null;
  siteCity?: string | null;
  siteState?: string | null;
  siteZip?: string | null;
  siteCountry: string;
  countryName?: string | null;
  usTerritoryInd?: string | null;
  zipMask?: string | null;
  phoneMask?: string | null;
  sitePhoneNum?: string | null;
  storeNum?: string | null;
  custSiteCd?: string | null;
  nickname?: string | null;
  statusCd: string;
  statusDesc?: string | null;
  siteTypeCd: string;
  siteTypeDesc?: string | null;
  siteBusinessId?: number | null;
  siteBusinessDesc?: string | null;
  activeInd: string;
  siteLockedInd: string;
  clientUid?: string | null;
  clientId?: number | null;
  clientName?: string | null;
  caLocationCd?: string | null;
  incidentEmails?: string | null;
  /** The region (zone) and its text. */
  zone?: number | null;
  zoneDesc?: string | null;
  /** The legacy "Zone" (dispatch zone). */
  dispatchZone?: number | null;
  latitude?: string | null;
  longitude?: string | null;
  enteredBy: number;
  enteredByName?: string | null;
  createdDt: string;
  lastUpdateUserId: number;
  lastUpdateUserName?: string | null;
  lastUpdateDt: string;
  rowVersion: string;
}

export interface SiteSaveRequest {
  siteName: string;
  siteAddr1: string;
  siteAddr2: string | null;
  siteCity: string | null;
  siteState: string | null;
  siteZip: string;
  siteCountry: string;
  sitePhoneNum: string | null;
  storeNum: string | null;
  custSiteCd: string | null;
  nickname: string | null;
  statusCd: string;
  siteTypeCd: string;
  siteBusinessId: number | null;
  clientUid: string | null;
  caLocationCd: string | null;
  incidentEmails: string | null;
  activeInd: Flag;
  siteLockedInd: Flag;
}

export interface SiteUpdateRequest extends SiteSaveRequest {
  rowVersion: string;
}

/** The user's legacy sub-form permission "Edit Locked Sites". */
export interface SiteOptions {
  editLockedSitesPermission: SubFormPermission;
}

export interface SiteCountryLookup {
  countryCode: string;
  countryName: string;
  zipMask?: string | null;
  phoneMask?: string | null;
  usTerritoryInd?: string | null;
}

export interface SiteCodeOption {
  code: string;
  description: string;
}

/** An active Cherwell client: Client ID, Client Name, Client Code (client_uid) and Client Prefix. */
export interface SiteClientOption {
  clientId: number;
  clientUid: string;
  clientName?: string | null;
  locationPrefix?: string | null;
}

export interface SiteLookupCode {
  code: string;
  description: string;
  defaultInd: string;
}

export interface SiteBusinessOption {
  siteBusinessId: number;
  description: string;
}

/** The statuses, types and client banners of a client, with the defaults a new site or a client change selects. */
export interface SiteClientCodes {
  statuses: SiteLookupCode[];
  types: SiteLookupCode[];
  businesses: SiteBusinessOption[];
  defaultStatusCd?: string | null;
  defaultSiteTypeCd?: string | null;
}

export interface SiteCityOption {
  city: string;
  state: string;
  /** The USPS preferred (last line) city of the zip. */
  preferred: boolean;
}

/** The cities of a zip and the Region and Zone the site gets. */
export interface SiteZipLookup {
  zip: string;
  cities: SiteCityOption[];
  zone?: number | null;
  zoneDesc?: string | null;
  dispatchZone?: number | null;
}

export interface SiteSearchQuery {
  searchBy: SiteSearchMode;
  search: string;
  page: number;
  pageSize: number;
  sortBy?: string;
  desc?: boolean;
}

export interface SiteContactSummary {
  contactId: number;
  contactFirstName?: string | null;
  contactLastName?: string | null;
  titleDesc?: string | null;
  vndrUserId?: string | null;
  contactTypeCd: string;
  contactTypeDesc?: string | null;
  contactEmailAddr?: string | null;
  activeInd: string;
}

export interface SiteContactPhoneDto {
  contactPhoneNumId: number;
  contactPhoneTypeInd: string;
  contactPhoneNum: string;
  contactPhoneExt?: string | null;
  rowVersion: string;
}

export interface SiteContactDto {
  contactId: number;
  siteId: number;
  contactFirstName?: string | null;
  contactLastName?: string | null;
  contactTypeCd: string;
  titleDesc?: string | null;
  vndrUserId?: string | null;
  contactEmailAddr?: string | null;
  contactAddr1?: string | null;
  contactAddr2?: string | null;
  contactCity?: string | null;
  contactState?: string | null;
  contactZip?: string | null;
  contactCountry: string;
  activeInd: string;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  lastUpdateUserName?: string | null;
  rowVersion: string;
  phones: SiteContactPhoneDto[];
}

export interface SiteContactPhoneRequest {
  contactPhoneNumId: number;
  contactPhoneTypeInd: string;
  contactPhoneNum: string;
  contactPhoneExt: string | null;
  rowVersion: string | null;
}

export interface SiteContactSaveRequest {
  contactFirstName: string;
  contactLastName: string;
  contactTypeCd: string;
  titleDesc: string | null;
  vndrUserId: string | null;
  contactEmailAddr: string | null;
  contactAddr1: string | null;
  contactAddr2: string | null;
  contactCity: string | null;
  contactState: string | null;
  contactZip: string | null;
  contactCountry: string;
  activeInd: Flag;
  rowVersion: string | null;
  phones: SiteContactPhoneRequest[];
}

/** The comment of a site; a site without one has no comments text and no rowVersion. */
export interface SiteCommentDto {
  siteId: number;
  comments?: string | null;
  lastUpdateUserId?: number | null;
  lastUpdateUserName?: string | null;
  lastUpdateDt?: string | null;
  rowVersion?: string | null;
}

/** The first comment of a site sends no rowVersion; a change sends the rowVersion it read. */
export interface SiteCommentSaveRequest {
  comments: string;
  rowVersion: string | null;
}

/** One change of a site (site_chg). */
export interface SiteHistoryEntry {
  lastChangedDt: string;
  oldSiteName?: string | null;
  newSiteName?: string | null;
  oldSiteAddr1?: string | null;
  newSiteAddr1?: string | null;
  oldSiteCity?: string | null;
  newSiteCity?: string | null;
  oldSiteState?: string | null;
  newSiteState?: string | null;
  oldSiteZip?: string | null;
  newSiteZip?: string | null;
  oldStoreNum?: string | null;
  newStoreNum?: string | null;
  oldSitePhoneNum?: string | null;
  newSitePhoneNum?: string | null;
  oldSiteCountry?: string | null;
  newSiteCountry?: string | null;
  oldStatusCd?: string | null;
  newStatusCd?: string | null;
  reasonCd?: string | null;
  lastUpdateUserId: number;
  lastUpdatedBy?: string | null;
  lastUpdateDt: string;
  oldActiveInd?: string | null;
  newActiveInd?: string | null;
}

/** Legacy txtComment.MaxLength (site_comments.comments). */
export const SITE_COMMENT_MAX_LENGTH = 3000;

/** Menu name of the screen (permission View for reads, Update for writes). */
export const SITE_MENU = 'Sites';

/** Columns the API can sort the results by. */
export const SITE_SORT_KEYS = [
  'siteId',
  'siteName',
  'siteAddr1',
  'siteCity',
  'siteState',
  'siteZip',
  'siteCountry',
  'sitePhoneNum',
  'storeNum',
  'custSiteCd',
  'activeInd',
] as const;

/** Phone types of a site contact (PHONETYPESITE of the legacy BusinessData.xml). */
export const SITE_CONTACT_PHONE_TYPES: readonly { value: string; label: string }[] = [
  { value: 'P', label: 'PRIMARY' },
  { value: 'P2', label: 'PRIMARY2' },
  { value: 'F', label: 'FAX' },
];
