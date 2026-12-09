/** Contracts of /api/warehouse-bins. rowVersion is a base64 string sent back exactly as read. */
export type Flag = 'Y' | 'N';

export interface WhseBinDto {
  whseId: number;
  rack: string;
  upright: number;
  shelf: string;
  comments?: string | null;
  activeInd: Flag;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  rowVersion: string;
  /** Display field: not sortable, filterable or searchable. */
  lastUpdateUserName: string;
}

/** The key of a bin (the segments of its URL). */
export interface WhseBinKey {
  whseId: number;
  rack: string;
  upright: number;
  shelf: string;
}

export interface WhseBinCreateRequest extends WhseBinKey {
  comments: string | null;
  activeInd: Flag;
}

export interface WhseBinUpdateRequest {
  comments: string | null;
  activeInd: Flag;
  rowVersion: string;
}

export interface WarehouseLookup {
  whseId: number;
  whseDesc: string;
  whseAddr1?: string | null;
  whseCity?: string | null;
  whseState?: string | null;
  whseZip?: string | null;
}

export interface BinLocationLookup {
  rack: string;
  upright: number;
  shelf: string;
}

export interface WhseBinListQuery {
  page: number;
  pageSize: number;
  search?: string;
  sortBy?: string;
  desc?: boolean;
  activeOnly?: boolean;
  whseId?: number;
  rack?: string;
}

/** Menu name of the screen (permission View for reads, Update for writes). */
export const WAREHOUSE_BIN_MENU = 'WareHouse Bin';

export const WAREHOUSE_BIN_DEFAULT_SORT = 'whseId';
