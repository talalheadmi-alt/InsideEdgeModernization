/** Contracts of /api/client-site-lookups (legacy ClientSiteInfo: client_site_status and client_site_type). */
export interface CherwellClientOption {
  clientId: number;
  clientUid: string;
  clientName?: string | null;
  locationPrefix?: string | null;
}

/** A site status or site type code; defaultInd is "Y" on the client's default. */
export interface SiteLookupCode {
  code: string;
  description: string;
  defaultInd: 'Y' | 'N' | string;
}

export interface ClientSiteLookupsDto {
  clientId: number;
  clientUid: string;
  clientName?: string | null;
  statuses: SiteLookupCode[];
  availableStatuses: SiteLookupCode[];
  types: SiteLookupCode[];
  availableTypes: SiteLookupCode[];
}

export interface SaveClientSiteCodes {
  codes: string[];
  defaultCode: string | null;
}

/** A list left out (null) is not changed. */
export interface SaveClientSiteLookupsRequest {
  statuses: SaveClientSiteCodes | null;
  types: SaveClientSiteCodes | null;
}

export type SiteLookupKind = 'statuses' | 'types';

/** Legacy menu name (permission View for reads, Update for writes). */
export const CLIENT_SITE_LOOKUPS_MENU = 'ClientSiteInfo';

/** The legacy names of the two lists (message DEFAULT_REQUIRED parameter). */
export const SITE_LOOKUP_LABELS: Readonly<Record<SiteLookupKind, string>> = { statuses: 'Site Status', types: 'Site Type' };
