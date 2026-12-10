import { parseLocalDateTime } from '../../../../shared/utils/format';
import { DEFAULT_MAINTENANCE_ACCOUNTING_CODE, PRODUCT_LIMITS, ProductSearchBy, ProductTaxCodeOption } from '../models/products.models';

/** "2017-03-15T10:42:42.653" -> "03/15/2017" (legacy MM/dd/yyyy). */
export function formatLegacyDate(value: string | null | undefined): string {
  const date = parseLocalDateTime(value);
  if (!date) return '';
  const pad = (n: number): string => String(n).padStart(2, '0');
  return `${pad(date.getMonth() + 1)}/${pad(date.getDate())}/${date.getFullYear()}`;
}

const MONEY = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', minimumFractionDigits: 2, maximumFractionDigits: 2 });

/** Legacy Product ID text box: upper case, without " & ' < > (CommonUtility.ECharType.ProductIdAdd). */
export function cleanProductId(value: string): string {
  return value.toUpperCase().replace(/["&'<>]/g, '');
}

/** Legacy Product Desc text box: upper case, without < > (StandardFields). */
export function cleanDescription(value: string): string {
  return value.toUpperCase().replace(/[<>]/g, '');
}

/** Legacy comment boxes: without < > (CommentFields). */
export function removeAngleBrackets(value: string): string {
  return value.replace(/[<>]/g, '');
}

/** "$1,234.50". */
export function formatMoney(value: number | null | undefined): string {
  return value === null || value === undefined ? '' : MONEY.format(value);
}

export type ListPriceProblem = 'required' | 'format' | 'negative' | 'digits' | null;

/** Manufacturer List Price: required, not negative (legacy 20517), 7 digits before and 2 after the point (legacy 2037). */
export function listPriceProblem(text: string | null | undefined): ListPriceProblem {
  const value = (text ?? '').replace(/[$,\s]/g, '');
  if (!value) return 'required';
  if (value.startsWith('-')) return 'negative';
  if (!/^\d*(\.\d*)?$/.test(value) || value === '.') return 'format';
  const [whole, fraction = ''] = value.split('.');
  if (whole.replace(/^0+(?=\d)/, '').length > PRODUCT_LIMITS.priceWholeDigits || fraction.length > 2) return 'digits';
  return null;
}

export function parseListPrice(text: string): number {
  return Number(text.replace(/[$,\s]/g, ''));
}

/** The legacy search rules: two characters of a Product ID, three of a Product Desc, at most ten of a contained phrase. */
export function searchProblem(searchBy: ProductSearchBy, text: string): string | null {
  const value = text.trim();
  if (!value) return null;
  if (searchBy === 'productId' && value.length < PRODUCT_LIMITS.searchIdMin) return 'Enter at least 2 characters of the Product ID.';
  if (searchBy === 'productDesc' && value.length < PRODUCT_LIMITS.searchDescMin) return 'Enter at least 3 characters of the Product Desc.';
  if (searchBy === 'containedPhrase' && value.length > PRODUCT_LIMITS.searchPhraseMax) return 'Enter at most 10 characters of the contained phrase.';
  return null;
}

/** "MTC-AGREEMENTS (SM020200) - MAINTENANCE AGREEMENTS", the columns of the legacy tax code dropdowns. */
export function taxCodeLabel(option: ProductTaxCodeOption): string {
  const description = option.taxCdTypeDesc?.trim();
  return `${option.taxCdType} (${option.taxCd})${description ? ` - ${description}` : ''}`;
}

/** The tax code type a new product starts with as Maintenance Tax Code (accounting code SM020200), or ''. */
export function defaultMaintenanceTaxCode(options: ProductTaxCodeOption[]): string {
  return options.find((option) => option.taxCd.trim().toUpperCase() === DEFAULT_MAINTENANCE_ACCOUNTING_CODE)?.taxCdType ?? '';
}

/** A quantity of the component grid: digits only, at most six. */
export function quantityProblem(text: string): 'required' | 'positive' | 'large' | null {
  const value = text.trim();
  if (!value) return 'required';
  if (!/^\d+$/.test(value)) return 'positive';
  const number = Number(value);
  if (number <= 0) return 'positive';
  if (number > PRODUCT_LIMITS.quantityMax) return 'large';
  return null;
}
