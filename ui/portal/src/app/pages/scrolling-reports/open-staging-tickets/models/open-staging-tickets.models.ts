/** One row of the Staging Tickets grid (usp_OpenStagingTickets_Get_Data). */
export interface OpenStagingTicket {
  orderNumber: number;
  productTicketNumber: number | null;
  productDueDate: string | null;
  hold: string;
  productStatus: string | null;
  testRoomDate: string | null;
  laborTicketNumber: number;
  office: string | null;
  service: string | null;
  clientContract: string | null;
  siteName: string | null;
  cityStateCountry: string | null;
  scheduledTo: string | null;
  scheduledDate: string | null;
  overdue: boolean;
  escalated: boolean;
}
