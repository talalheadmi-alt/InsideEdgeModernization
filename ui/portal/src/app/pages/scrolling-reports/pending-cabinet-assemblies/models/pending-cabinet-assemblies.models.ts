/** One row of the Pending Cabinet Assemblies grid (legacy SR_PendingCabinetAssemblies.sql). */
export interface PendingCabinetAssembly {
  materialId: string;
  description: string;
  productionOrderNumber: string | null;
  startDate: string | null;
  inventoried: string;
  missingBackOrder: string | null;
  orderNumber: number;
  productTicketNumber: number;
  clientContract: string | null;
  siteName: string;
  cityStateCountry: string | null;
}

/** A contract of the entered client (legacy Contract Cd combo). */
export interface CabinetContract {
  contractCode: string;
  contractName: string | null;
  clientId: number;
  clientName: string;
}

/** A product of the ticket (legacy View Products dialog); serials holds its serial numbers, one per line. */
export interface CabinetProduct {
  productId: string;
  manufacturer: string | null;
  owner: string;
  productType: string | null;
  ordered: number;
  serials: string | null;
}

export interface CabinetSearch {
  warehouseId: number;
  clientId?: number;
  contractCode?: string;
}
