/** One row of the Shipments for Today and Late Shipments grids (usp_CriticalShip_GetShipmentToday / GetLateShipment). */
export interface CriticalShipment {
  ticketNumber: number;
  orderNumber: number;
  orderType: string | null;
  status: string | null;
  stage: string;
  siteName: string | null;
  cityStateCountry: string | null;
  shipVia: string | null;
  entryDate: string | null;
  dueDate: string | null;
  calculatedShipDate: string | null;
  daysLate: number | null;
  escalated: boolean;
}

export interface CriticalShipments {
  retrievedAt: string;
  today: CriticalShipment[];
  late: CriticalShipment[];
}
