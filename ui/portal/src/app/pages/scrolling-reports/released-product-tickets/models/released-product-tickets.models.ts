/** One row of the Released Product Tickets grid (usp_ReleasedProdtTkt_Get_ReleasedProdtTktDetails). */
export interface ReleasedProductTicket {
  orderNumber: number;
  ticketNumber: number;
  status: string | null;
  stage: string;
  sitePhone: string | null;
  phoneMask: string | null;
  clientContract: string | null;
  siteName: string | null;
  cityStateCountry: string | null;
  shipVia: string | null;
  entryDate: string | null;
  dueDate: string | null;
  escalated: boolean;
}

export interface PickingTicketAddress {
  name: string | null;
  address1: string | null;
  address2: string | null;
  city: string | null;
  state: string | null;
  zip: string | null;
  contact: string | null;
  phone: string | null;
  phoneMask: string | null;
}

export interface PickingTicketLine {
  productId: string;
  description: string | null;
  ownership: string;
  condition: string;
  quantityOrdered: number;
  serialIndicator: string;
  quantityOnHand: number | null;
  typeIndicator: string | null;
  location: string | null;
  serials: string | null;
  comments: string | null;
}

/** One picking ticket (legacy RptPickingTkt.rdlc). */
export interface PickingTicket {
  ticketNumber: number;
  orderNumber: number;
  printedAt: string;
  dueDate: string | null;
  siteCode: string | null;
  referenceNumber: string | null;
  storeNumber: string | null;
  poNumber: string | null;
  acuativeContact: string | null;
  showClientContract: boolean;
  clientName: string | null;
  contractName: string | null;
  customerCaption: string | null;
  customer: PickingTicketAddress;
  shipTo: PickingTicketAddress;
  shipVia: string | null;
  comments: string | null;
  stagingNote: string | null;
  lines: PickingTicketLine[];
}

export interface After5PmProduct {
  productId: string;
  manufacturer: string | null;
  description: string | null;
  quantityOrdered: number;
}

/** One ticket of the 5:00 PM report (legacy ReportAfter5PM.rdlc). */
export interface After5PmTicket {
  ticketNumber: number;
  orderNumber: number;
  dueDate: string | null;
  status: string | null;
  customerCaption: string;
  customer: string;
  operationsContact: string | null;
  shipVia: string;
  comments: string | null;
  inStaging: boolean;
  products: After5PmProduct[];
}
