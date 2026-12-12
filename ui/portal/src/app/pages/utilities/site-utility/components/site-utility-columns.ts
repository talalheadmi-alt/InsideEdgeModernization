import { SiteUtilityRow } from '../models/site-utility.models';

/** How a grid cell is edited: read only, free text, a number, Y/N, a lookup combo or a yes/no switch. */
export type SiteCellEditor = 'none' | 'text' | 'number' | 'yesNo' | 'status' | 'siteType' | 'boolean';

/** Which legacy row flag an edit sets: the site, the site_client row or both (Store Num and Cust Site Cd). */
export type SiteCellScope = 'site' | 'client' | 'both';

export interface SiteColumn {
  key: keyof SiteUtilityRow;
  label: string;
  editor: SiteCellEditor;
  scope?: SiteCellScope;
  maxLength?: number;
  /** Read-only display of a date or a lookup. */
  display?: 'date' | 'dateTime' | 'zone' | 'country';
}

/**
 * The legacy SiteUtility grid columns in order (Site Client Store Num and Site Client Active? are left out: the legacy
 * Site entity had no such values and usp_i_u_site_siteclient does not read them). The columns tagged for site_client
 * in the legacy grid set siteClientUpdated; Store Num and Cust Site Cd set both flags; every other edit sets siteUpdated.
 * Widths are the site and site_client column sizes.
 */
export const SITE_COLUMNS: readonly SiteColumn[] = [
  { key: 'siteId', label: 'Site ID', editor: 'none' },
  { key: 'siteName', label: 'Site Name', editor: 'text', maxLength: 50 },
  { key: 'address1', label: 'Address 1', editor: 'text', maxLength: 100 },
  { key: 'address2', label: 'Address 2', editor: 'text', maxLength: 100 },
  { key: 'city', label: 'City', editor: 'none' },
  { key: 'state', label: 'State', editor: 'none' },
  { key: 'zip', label: 'Zip', editor: 'none' },
  { key: 'phone', label: 'Site Phone', editor: 'text', maxLength: 20 },
  { key: 'phoneExtension', label: 'Site Phone Ext', editor: 'text', maxLength: 10 },
  { key: 'country', label: 'Country', editor: 'none', display: 'country' },
  { key: 'storeNumber', label: 'Store Num', editor: 'text', scope: 'both', maxLength: 15 },
  { key: 'zone', label: 'Region', editor: 'none', display: 'zone' },
  { key: 'enteredByName', label: 'Entered By', editor: 'none' },
  { key: 'createdDate', label: 'Created dt', editor: 'none', display: 'dateTime' },
  { key: 'lastUpdatedBy', label: 'Last Updated By', editor: 'none' },
  { key: 'lastUpdateDate', label: 'Last Updated', editor: 'none', display: 'dateTime' },
  { key: 'statusCode', label: 'Status', editor: 'status' },
  { key: 'statusTypeIndicator', label: 'Status Type Ind', editor: 'text', maxLength: 5 },
  { key: 'activeIndicator', label: 'Active', editor: 'yesNo' },
  { key: 'dispatchZone', label: 'Dispatch Zone', editor: 'number' },
  { key: 'siteTypeCode', label: 'Site Type', editor: 'siteType' },
  { key: 'siteBusinessId', label: 'Site Business ID', editor: 'number' },
  { key: 'siteLockedIndicator', label: 'Site Locked?', editor: 'yesNo' },
  { key: 'nickname', label: 'Client Site Name', editor: 'text', maxLength: 50 },
  { key: 'customerSiteCode', label: 'Cust Site Cd', editor: 'text', scope: 'both', maxLength: 20 },
  { key: 'notes', label: 'Notes', editor: 'text' },
  { key: 'latitude', label: 'Latitude', editor: 'number' },
  { key: 'longitude', label: 'Longitude', editor: 'number' },
  { key: 'geocodeSource', label: 'Geocode Source', editor: 'text', maxLength: 1 },
  { key: 'geocodeComments', label: 'Geocode Comments', editor: 'text', maxLength: 255 },
  { key: 'caCondition', label: 'CA Condition', editor: 'text', maxLength: 15 },
  { key: 'conditionUpdateDate', label: 'Condition Update Date', editor: 'none', display: 'dateTime' },
  { key: 'clientUserId', label: 'Client Uid', editor: 'none' },
  { key: 'caLocationCode', label: 'CA Location Cd', editor: 'text', scope: 'client', maxLength: 50 },
  { key: 'incidentEmails', label: 'Incident Emails', editor: 'text', scope: 'client', maxLength: 200 },
  { key: 'chwSync', label: 'Chw Sync', editor: 'boolean', scope: 'client' },
  { key: 'siteLocalDate', label: 'Site Local Dt', editor: 'none', display: 'dateTime' },
  { key: 'useIncidentEmailsForNoi', label: 'Use Incident Emails for NOI', editor: 'boolean', scope: 'client' },
  { key: 'noiEnabled', label: 'Noi Enabled', editor: 'boolean', scope: 'client' },
];

/** The row after an edit, with the legacy rvSiteList_CellValueChanged flags. */
export function editSite(row: SiteUtilityRow, column: SiteColumn, value: SiteUtilityRow[keyof SiteUtilityRow]): SiteUtilityRow {
  const scope = column.scope ?? 'site';
  return {
    ...row,
    [column.key]: value,
    siteUpdated: row.siteUpdated || scope !== 'client',
    siteClientUpdated: row.siteClientUpdated || scope !== 'site',
  };
}

/** The legacy CellValidating messages: Store Num and Site Code must be unique in the grid. */
export function duplicateMessages(rows: readonly SiteUtilityRow[]): string[] {
  const duplicated = (value: (row: SiteUtilityRow) => string | null): boolean => {
    const seen = new Set<string>();
    for (const row of rows) {
      const text = value(row)?.trim();
      if (!text) continue;
      if (seen.has(text)) return true;
      seen.add(text);
    }
    return false;
  };
  return [
    ...(duplicated((r) => r.storeNumber) ? ['Store Num must be unique.'] : []),
    ...(duplicated((r) => r.customerSiteCode) ? ['Site Code must be unique.'] : []),
  ];
}
