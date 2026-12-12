/** A parent warehouse of the legacy Select Warehouse combo. */
export interface ScrollingWarehouse {
  whseId: number;
  whseDesc: string;
  whseAddr1: string | null;
  whseCity: string | null;
  whseState: string | null;
  whseZip: string | null;
}

/** GET {screen}/options: the warehouses, the refresh interval (0 = none) and whether the user may stop the refresh. */
export interface ScrollingReportOptions {
  refreshSeconds: number;
  canStopRefresh: boolean;
  warehouses: ScrollingWarehouse[];
}

/** The rows of a retrieve with the server time they were read at. */
export interface ScrollingReportRows<T> {
  retrievedAt: string;
  rows: T[];
}

/** Legacy message 234 (also returned by the API as the warehouseId error). */
export const SELECT_WAREHOUSE_MESSAGE = 'Please select Warehouse.';
/** Legacy message 235. */
export const NO_DATA_MESSAGE = 'No data Found.';
/** Legacy message 1042. */
export const NO_RECORDS_MESSAGE = 'No Records found.';
/** Legacy message 111130. */
export const NO_WAREHOUSE_DATA_MESSAGE = 'No data found for the selected Warehouse.';
