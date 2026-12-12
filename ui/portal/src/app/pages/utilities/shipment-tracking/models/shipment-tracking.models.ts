/** Legacy menu_name of Utilities > Shipment Tracking. */
export const SHIPMENT_TRACKING_MENU = 'ShipmentTracking';

/** The carrier radio buttons: FedEx (FED) or UPS. */
export type TrackingCarrier = 'FED' | 'UPS';

export interface ShipmentTrackingSearch {
  carrier: TrackingCarrier;
  fromDate: string;
  toDate: string;
  ticketNumber?: number;
  clientId?: number;
  contractCode?: string;
}

export interface ShipmentTrackingRow {
  orderNumber: number | null;
  ticketNumber: number;
  client: string | null;
  contractCode: string | null;
  siteName: string | null;
  storeNumber: string | null;
  dueDate: string | null;
  city: string | null;
  trackingNumber: string | null;
  shipCode: string | null;
  shipDescription: string | null;
  shipDate: string | null;
  currentStatus: string | null;
  /** YES when the shipment can still be tracked (not delivered, no error). */
  trackIt: string | null;
  statusDate: string | null;
  lastLocation: string | null;
  estimatedDeliveryDate: string | null;
  deliveryLocation: string | null;
  signatureName: string | null;
  lastUpdateDate: string | null;
  notes: string | null;
  carrierCode: string | null;
  exceptionCode: string | null;
  deliveryAttempts: number | null;
}

export interface TrackingKey {
  ticketNumber: number;
  trackingNumber: string;
}

export interface TrackingFailure {
  ticketNumber: number;
  trackingNumber: string;
  code: string;
  message: string;
}

export interface UpdateTrackingResult {
  rows: ShipmentTrackingRow[];
  tracked: number;
  failures: TrackingFailure[];
}
