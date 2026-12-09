/** Contracts of /api/automated-reports/client-inventory. Check boxes are 0/1; rowVersion is base64, sent back as read. */
export type Flag = 'Y' | 'N';
export type Bit = 0 | 1;

export interface ClientInventoryReportDto {
  recordId: number;
  clientId: number;
  /** Contract codes separated by ','. */
  contractCd?: string | null;
  toEmail: string;
  bccEmail?: string | null;
  rptFreq: string;
  rptFormat: string;
  includeSubWhse: number;
  reportType: number;
  includeField: number;
  includeVendor: number;
  includeClientPo: number;
  onlyShortages: number;
  /** "templateId-attributeId" separated by ','. */
  appAttributes?: string | null;
  excelFriendly: number;
  comments?: string | null;
  activeInd: Flag;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  rowVersion: string;
  /** Display fields: not sortable, filterable or searchable. */
  clientName?: string | null;
  lastUpdateUserName?: string | null;
}

export interface ClientInventoryReportRequest {
  clientId: number;
  contractCd: string | null;
  toEmail: string;
  bccEmail: string | null;
  rptFreq: string;
  rptFormat: string;
  includeSubWhse: Bit;
  reportType: number;
  includeField: Bit;
  includeVendor: Bit;
  includeClientPo: Bit;
  onlyShortages: number;
  appAttributes: string | null;
  excelFriendly: Bit;
  comments: string | null;
  activeInd: Flag;
}

export interface ClientInventoryReportUpdateRequest extends ClientInventoryReportRequest {
  rowVersion: string;
}

export interface ClientInventoryListQuery {
  page: number;
  pageSize: number;
  search?: string;
  sortBy?: string;
  desc?: boolean;
  activeOnly?: boolean;
}

/** Menu name of the screen (permission View for reads, Update for writes). */
export const CLIENT_INVENTORY_MENU = 'Client Inventory Report';

export const CLIENT_INVENTORY_DISPLAY_FIELDS = ['clientName', 'lastUpdateUserName'] as const;
