/** Legacy menu_name of Utilities > Site Utility. */
export const SITE_UTILITY_MENU = 'SiteUtility';

export interface UtilityCodeOption {
  code: string;
  description: string;
}

export interface CherwellClient {
  clientId: number;
  clientUid: string;
  clientName?: string | null;
  locationPrefix?: string | null;
}

export interface SiteUtilityLookups {
  clients: CherwellClient[];
  zones: UtilityCodeOption[];
  countries: UtilityCodeOption[];
}

/** A site of the grid (site and site_client columns) and what Save must write. */
export interface SiteUtilityRow {
  siteId: number;
  siteName: string | null;
  address1: string | null;
  address2: string | null;
  city: string | null;
  state: string | null;
  zip: string | null;
  phone: string | null;
  phoneExtension: string | null;
  country: string | null;
  storeNumber: string | null;
  zone: number | null;
  enteredByName: string | null;
  createdDate: string | null;
  lastUpdatedBy: string | null;
  lastUpdateDate: string | null;
  statusCode: string | null;
  statusTypeIndicator: string | null;
  activeIndicator: string | null;
  dispatchZone: number | null;
  siteTypeCode: string | null;
  siteBusinessId: number | null;
  siteLockedIndicator: string | null;
  nickname: string | null;
  customerSiteCode: string | null;
  notes: string | null;
  latitude: number | null;
  longitude: number | null;
  geocodeSource: string | null;
  geocodeComments: string | null;
  caCondition: string | null;
  conditionUpdateDate: string | null;
  clientUserId: string | null;
  caLocationCode: string | null;
  incidentEmails: string | null;
  chwSync: boolean | null;
  siteLocalDate: string | null;
  useIncidentEmailsForNoi: boolean | null;
  noiEnabled: boolean | null;
  siteUpdated: boolean;
  siteClientUpdated: boolean;
  newSiteClient: boolean;
}

export interface SiteUtilityData {
  clientId: number;
  clientUid: string;
  sites: SiteUtilityRow[];
  statuses: UtilityCodeOption[];
  siteTypes: UtilityCodeOption[];
  defaultStatusCode: string | null;
  defaultSiteTypeCode: string | null;
  canEditLockedSites: boolean;
}
