/**
 * Contracts of /api/client-shipping-markup (legacy table cc_ship_method). A row is identified by client, contract and
 * shipping code; contractCd is null when the markup is for every contract of the client. rowVersion is base64.
 */
export interface ClientShippingMarkupDto {
  clientId: number;
  contractCd?: string | null;
  shipCd: string;
  markupPct: number;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  rowVersion: string;
  /** Display fields: not sortable, filterable or searchable. */
  clientName?: string | null;
  contractName?: string | null;
  shipDesc?: string | null;
  carrierCd?: string | null;
  lastUpdateUserName?: string | null;
}

export interface ClientShippingMarkupCreateRequest {
  clientId: number;
  contractCd: string | null;
  shipCd: string;
  markupPct: number;
}

/** Only the markup changes: the key columns were read-only in the legacy grid. */
export interface ClientShippingMarkupUpdateRequest {
  markupPct: number;
  rowVersion: string;
}

export interface ClientShippingMarkupKey {
  clientId: number;
  contractCd?: string | null;
  shipCd: string;
}

export interface ShipMarkupClientLookup {
  clientId: number;
  clientName: string;
}

export interface ShipMarkupContractLookup {
  clientId: number;
  clientName: string;
  contractCd: string;
  contractName?: string | null;
}

export interface ShipMarkupMethodLookup {
  shipCd: string;
  shipDesc: string;
  carrierCd?: string | null;
  activeInd: string;
}

export interface ClientShippingMarkupListQuery {
  page: number;
  pageSize: number;
  search?: string;
  sortBy?: string;
  desc?: boolean;
}

/** Legacy menu name (permission View for reads, Update for writes). */
export const CLIENT_SHIPPING_MARKUP_MENU = 'Client Shipping Methods';

export const CLIENT_SHIPPING_MARKUP_DISPLAY_FIELDS = ['clientName', 'contractName', 'shipDesc', 'carrierCd', 'lastUpdateUserName'] as const;
