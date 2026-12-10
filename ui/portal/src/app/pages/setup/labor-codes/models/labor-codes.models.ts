/** Contracts of /api/labor-codes. Flags are "Y"/"N"; rowVersion is a base64 string sent back exactly as read. */
export type Flag = 'Y' | 'N';

/** Permission level of a legacy sub-form permission. */
export type SubFormPermission = 'Update' | 'View' | 'None';

/** The legacy search control modes: "Labor CD", "Labor Desc" and "Labor Class Code". */
export type LaborCodeSearchBy = 'code' | 'description' | 'class';

export interface LaborCodeDto {
  laborCd: string;
  laborTypeCd: string;
  laborDesc: string;
  listPrice?: number | null;
  activeInd: string;
  numOfTrips?: number | null;
  etc?: number | null;
  comments?: string | null;
  commonInd?: string | null;
  laborClassCd?: string | null;
  restrictedInd?: string | null;
  taxCdType?: string | null;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  rowVersion: string;
  /** Display fields. */
  laborTypeDesc?: string | null;
  laborClassDesc?: string | null;
  taxCdTypeDesc?: string | null;
  lastUpdateUserName?: string | null;
}

export interface LaborCodeListItem {
  laborCd: string;
  laborDesc: string;
  laborTypeCd: string;
  laborTypeDesc?: string | null;
  laborClassCd?: string | null;
  laborClassDesc?: string | null;
  taxCdType?: string | null;
  listPrice?: number | null;
  etc?: number | null;
  numOfTrips?: number | null;
  activeInd: string;
  commonInd?: string | null;
  restrictedInd?: string | null;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  lastUpdateUserName?: string | null;
}

export interface LaborCodeCreateRequest {
  laborCd: string;
  laborDesc: string;
  laborTypeCd: string;
  laborClassCd: string;
  taxCdType: string;
  listPrice: number;
  etc: number;
  numOfTrips: number;
  comments: string | null;
  commonInd: Flag;
  restrictedInd: Flag;
  activeInd: Flag;
}

export type LaborCodeUpdateRequest = Omit<LaborCodeCreateRequest, 'laborCd'> & { rowVersion: string };

export interface LaborCodeListQuery {
  page: number;
  pageSize: number;
  searchBy: LaborCodeSearchBy;
  /** First letters of the code or the description. */
  search?: string;
  laborClassCd?: string;
  activeOnly?: boolean;
  sortBy?: string;
  desc?: boolean;
}

/** An active labor type or labor class. */
export interface LaborCodeOption {
  code: string;
  description: string;
}

/** An active tax code: the tax code type (saved), its accounting code and description. */
export interface LaborTaxCodeOption {
  taxCdType: string;
  taxCd: string;
  taxCdTypeDesc?: string | null;
}

/** The user's legacy sub-form permission "labor rates" (Client Profile). */
export interface LaborCodeScreenOptions {
  laborRatesPermission: SubFormPermission;
}

export interface LaborRateDto {
  dayId: number;
  hourId: number;
  straightTimeRate: number;
  minimumBillingHours: number;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  rowVersion: string;
}

export interface LaborRateSheet {
  clientId: number;
  clientName?: string | null;
  contractCd: string;
  contractName?: string | null;
  isFinalized: boolean;
  rates: LaborRateDto[];
}

export interface LaborRateCellRequest {
  dayId: number;
  hourId: number;
  straightTimeRate: number;
  minimumBillingHours: number;
  rowVersion: string | null;
}

export interface LaborRateSaveRequest {
  clientId: number;
  contractCd: string;
  rates: LaborRateCellRequest[];
}

export interface LaborRateSaveResult {
  processedHours: number;
  sheet: LaborRateSheet;
}

export interface LaborRateCopyRequest {
  clientId: number;
  contractCd: string;
  fromClientId: number | null;
  fromContractCd: string | null;
  useStandardRates: boolean;
}

export interface LaborRateCopyResult {
  copiedRates: number;
  sheet: LaborRateSheet;
}

export interface LaborRateClientOption {
  clientId: number;
  clientName: string;
  activeInd: string;
}

export interface LaborRateContractOption {
  contractCd: string;
  contractName?: string | null;
  finalizedInd: string;
  endDt: string;
  rateCount: number;
}

/** Menu name of the screen (permission View for reads, Update for writes). */
export const LABOR_CODE_MENU = 'Labor Codes';

/** Columns the API cannot sort (display fields). */
export const LABOR_CODE_DISPLAY_FIELDS = ['lastUpdateUserName'] as const;

/** Legacy Instructions.xml LABORCODE/NOTE, shown by the information icon of the legacy screen. */
export const LABOR_CODE_NOTE =
  "Note: The 'Active' check box indicates whether the entry is to appear in dropdown lists as a valid 'code'. Codes appearing in dropdowns cannot be deleted.";

/** Problem codes of the labor rates API. */
export const LaborRateProblemCodes = {
  forbidden: 'labor_rates.forbidden',
  contractFinalized: 'labor_rates.contract_finalized',
  copySourceNotFound: 'labor_rates.copy_source_not_found',
  copySourceEmpty: 'labor_rates.copy_source_empty',
} as const;
