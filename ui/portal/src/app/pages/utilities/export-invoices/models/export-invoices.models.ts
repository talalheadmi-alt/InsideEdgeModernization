/** Legacy menu_name of Utilities > Export Invoices. */
export const EXPORT_INVOICES_MENU = 'UtilExportInvoices';

export interface ExportInvoicesRequest {
  exportAll: boolean;
}

export interface UtilityMessage {
  message: string;
}
