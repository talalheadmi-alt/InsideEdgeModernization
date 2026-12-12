/** Legacy menu_name of Utilities > Mass Update Labor Comments. */
export const LABOR_COMMENTS_MENU = 'UpdateLaborComments';

/** The legacy ---ALL--- choice of the Service Type and Status combos. */
export const ALL = 'ALL';

export interface UtilityCodeOption {
  code: string;
  description: string;
}

export interface LaborCommentSearch {
  clientId: number;
  contractCode: string;
  serviceTypeCode: string;
  statusCode: string;
  commentTypeCode: string;
}

export interface LaborCommentTicket {
  ticketNumber: number;
  orderNumber: number;
  serviceTypeCode: string | null;
  serviceTypeDescription: string | null;
  statusCode: string | null;
  statusDescription: string | null;
  laborTypeCode: string | null;
  comments: string | null;
  /** Base64 curr_timestamp of the comment row (null when the ticket has no comment of the type yet). */
  rowVersion: string | null;
  siteName: string | null;
  siteAddress: string | null;
  siteCity: string | null;
  siteState: string | null;
  siteZip: string | null;
}

export interface LaborCommentTicketKey {
  ticketNumber: number;
  rowVersion: string | null;
}

export interface UpdateLaborCommentsRequest {
  commentTypeCode: string;
  comment: string;
  tickets: LaborCommentTicketKey[];
}

export interface UpdateLaborCommentsResult {
  updated: number;
  failedTickets: number[];
}
