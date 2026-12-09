/** Contracts of /api/automated-reports/client-receiving. Check boxes are 0/1; rowVersion is base64, sent back as read. */
export type Flag = 'Y' | 'N';
export type Bit = 0 | 1;

export interface ClientReceivingReportDto {
  recordId: number;
  clientId: number;
  /** Sub-client ids separated by ','. */
  subclientId?: string | null;
  /** Contract codes separated by ','. */
  contractCd?: string | null;
  toEmail: string;
  bccEmail?: string | null;
  rptFreq: string;
  rptFormat: string;
  includeRma: number;
  reportType: number;
  appAttributes?: string | null;
  excelFriendly: number;
  comments?: string | null;
  activeInd: Flag;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  rowVersion: string;
  clientName?: string | null;
  lastUpdateUserName?: string | null;
}

export interface ClientReceivingReportRequest {
  clientId: number;
  subclientId: string | null;
  contractCd: string | null;
  toEmail: string;
  bccEmail: string | null;
  rptFreq: string;
  rptFormat: string;
  includeRma: Bit;
  reportType: number;
  appAttributes: string | null;
  excelFriendly: Bit;
  comments: string | null;
  activeInd: Flag;
}

export interface ClientReceivingReportUpdateRequest extends ClientReceivingReportRequest {
  rowVersion: string;
}

export interface ReportSubclientOption {
  subclientId: number;
  subclientName: string;
}

export interface ClientReceivingListQuery {
  page: number;
  pageSize: number;
  search?: string;
  sortBy?: string;
  desc?: boolean;
  activeOnly?: boolean;
}

/** Menu name of the screen (permission View for reads, Update for writes). */
export const CLIENT_RECEIVING_MENU = 'Client Receiving Report';

export const CLIENT_RECEIVING_DISPLAY_FIELDS = ['clientName', 'lastUpdateUserName'] as const;
