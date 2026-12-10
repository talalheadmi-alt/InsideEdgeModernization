/** Contracts of /api/products. Flags are "Y"/"N"; rowVersion is a base64 string sent back exactly as read. */
export type Flag = 'Y' | 'N';

/** Permission level of a legacy sub-form permission. */
export type SubFormPermission = 'Update' | 'View' | 'None';

/** The four search modes of the legacy search control. */
export type ProductSearchBy = 'productId' | 'productDesc' | 'prodClassCd' | 'containedPhrase';

export interface ProductListItem {
  productKey: number;
  productId: string;
  manufId: number;
  productDesc: string;
  manufName?: string | null;
  manufShortName?: string | null;
  prodClassCd?: string | null;
  stockingCd?: string | null;
  prodInvTypeCd: string;
  serialInd: string;
  countableInd?: string | null;
  bundledProdInd: string;
  activeInd: string;
  mfgListPrice: number;
  lastUpdateDt: string;
}

export interface ProductDto {
  productKey: number;
  productId: string;
  manufId: number;
  productDesc: string;
  prodInvTypeCd: string;
  stockingCd?: string | null;
  prodClassCd?: string | null;
  serialInd: string;
  mfgListPrice: number;
  lastCost: number;
  commissionBaseAmt: number;
  countableInd: string;
  activeInd: string;
  comments?: string | null;
  bundledProdInd: string;
  taxCdType?: string | null;
  maintTaxCdType?: string | null;
  prod360ConsumableInd: string;
  enteredBy: number;
  enteredDt: string;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  rowVersion: string;
  manufName?: string | null;
  manufShortName?: string | null;
  prodClassDesc?: string | null;
  stockingDesc?: string | null;
  prodInvTypeDesc?: string | null;
  enteredByName?: string | null;
  lastUpdateUserName?: string | null;
  /** The product has component parts: Bundled Product cannot be cleared. */
  hasComponents: boolean;
}

export interface ProductSaveFields {
  productDesc: string;
  prodClassCd: string | null;
  mfgListPrice: number;
  stockingCd: string;
  taxCdType: string;
  maintTaxCdType: string | null;
  prodInvTypeCd: string;
  comments: string | null;
  activeInd: Flag;
  serialInd: Flag;
  countableInd: Flag;
  bundledProdInd: Flag;
  prod360ConsumableInd: Flag;
}

export interface ProductCreateRequest extends ProductSaveFields {
  productId: string;
  manufId: number;
}

export interface ProductUpdateRequest extends ProductSaveFields {
  rowVersion: string;
}

export interface ProductManufacturerOption {
  manufId: number;
  manufName: string;
  manufShortName: string;
}

export interface ProductCodeOption {
  code: string;
  description: string;
}

/** An active tax code: the type is saved, the accounting code is shown. */
export interface ProductTaxCodeOption {
  taxCdType: string;
  taxCd: string;
  taxCdTypeDesc?: string | null;
}

/** The user's legacy sub-form permissions "BundledProduct", "InternalComments" and "chkSerialInd". */
export interface ProductOptions {
  componentsPermission: SubFormPermission;
  commentsPermission: SubFormPermission;
  serialIndicatorPermission: SubFormPermission;
}

export interface ProductHistoryDto {
  lastChangedDt: string;
  lastUpdatedBy?: string | null;
  lastUpdateDt: string;
  oldActiveInd?: string | null;
  newActiveInd?: string | null;
  oldSerialInd?: string | null;
  newSerialInd?: string | null;
  oldProdInvTypeCd?: string | null;
  newProdInvTypeCd?: string | null;
  oldMfgListPrice: number;
  newMfgListPrice: number;
  oldBundledProdInd?: string | null;
  newBundledProdInd?: string | null;
  oldCountableInd?: string | null;
  newCountableInd?: string | null;
  mergedToProductId?: string | null;
  mergedToManufId?: number | null;
  oldTaxCdType?: string | null;
  newTaxCdType?: string | null;
  oldMaintTaxCdType?: string | null;
  newMaintTaxCdType?: string | null;
  oldProd360ConsumableInd?: string | null;
  newProd360ConsumableInd?: string | null;
}

export interface ProductComponentDto {
  productId: string;
  manufId: number;
  productDesc?: string | null;
  manufName?: string | null;
  manufShortName?: string | null;
  mfgListPrice: number;
  qty: number;
  activeInd?: string | null;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  rowVersion: string;
}

export interface ProductComponentsDto {
  product: ProductDto;
  parts: ProductComponentDto[];
  /** The product was assembled or dismantled in inventory transfers (legacy warning 20511). */
  hasAssemblyTransfers: boolean;
}

export interface ProductPartCandidate {
  productId: string;
  manufId: number;
  productDesc?: string | null;
  manufName?: string | null;
  manufShortName?: string | null;
  mfgListPrice: number;
  serialInd?: string | null;
}

/** A line of the component grid; a stored line sends its original key and rowVersion. */
export interface ProductComponentLineRequest {
  productId: string;
  manufId: number;
  qty: number | null;
  originalProductId?: string;
  originalManufId?: number;
  rowVersion?: string;
}

export interface RemovedProductComponentRequest {
  productId: string;
  manufId: number;
  rowVersion: string;
}

export interface ProductComponentsSaveRequest {
  /** Left out: the comments do not change. */
  comments?: string | null;
  rowVersion?: string;
  parts: ProductComponentLineRequest[];
  removed: RemovedProductComponentRequest[];
}

export interface ProductCommentDto {
  /** comment_dt as yyyyMMddHHmmssfff. */
  commentKey: string;
  commentDt: string;
  commentTypeCd?: string | null;
  commentTypeDesc?: string | null;
  comments: string;
  lastUpdatedBy?: string | null;
  lastUpdateDt: string;
  rowVersion: string;
}

export interface ProductCommentAddRequest {
  commentTypeCd: string;
  comments: string;
}

export interface ProductListQuery {
  page: number;
  pageSize: number;
  searchBy?: ProductSearchBy;
  search?: string;
  sortBy?: string;
  desc?: boolean;
  activeOnly?: boolean;
}

/** Menu name of the screen (permission View for reads, Update for writes). */
export const PRODUCT_MENU = 'Product Maintain';

export const PRODUCT_SEARCH_MODES: readonly { value: ProductSearchBy; label: string }[] = [
  { value: 'productId', label: 'Product ID' },
  { value: 'productDesc', label: 'Product Desc' },
  { value: 'prodClassCd', label: 'Product Class Cd' },
  { value: 'containedPhrase', label: 'Contained Phrase' },
];

/** Limits of the legacy text boxes and grids. */
export const PRODUCT_LIMITS = {
  productId: 36,
  productDesc: 80,
  comments: 255,
  internalComment: 500,
  newProductMin: 2,
  searchIdMin: 2,
  searchDescMin: 3,
  searchPhraseMax: 10,
  partSearchMin: 2,
  quantityMax: 999_999,
  priceWholeDigits: 7,
} as const;

/** A new product starts with the Maintenance Tax Code whose accounting code is SM020200. */
export const DEFAULT_MAINTENANCE_ACCOUNTING_CODE = 'SM020200';
