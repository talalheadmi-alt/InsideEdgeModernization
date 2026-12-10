import { parseLocalDateTime, toIsoDate } from '../../../../shared/utils/format';
import { PercentageRowState, QuotaPercentageKey, QuotaRowState } from '../models/employee-sales-quota.models';

/** The rules of the legacy Employee Sales Commission Setup form (Employee\EmpSalesCommission.cs). */

export const COMMISSION_ON_ACCOUNT = 'A';
export const COMMISSION_ON_TOTAL_ACCOUNT = 'T';
export const COMMISSION_NOT_PAID = 'N';

/** The smalldatetime range of the date columns. */
export const MIN_DATE = '1900-01-01';
export const MAX_DATE = '2079-06-06';

/** quota_amt is decimal(13,2); the percentage columns are decimal(10,2). */
export const QUOTA_WHOLE_DIGITS = 11;
export const PERCENTAGE_WHOLE_DIGITS = 8;
export const DECIMAL_PLACES = 2;

/** The legacy search control looks up last names from the third letter. */
export const NAME_SEARCH_MIN_LETTERS = 3;

export const EFFECTIVE_DATE_CAPTION = 'Effective Date';
export const QUOTA_AMOUNT_CAPTION = 'Quota Amount';
export const MINIMUM_CAPTION = 'Min Percentage Value';
export const MAXIMUM_CAPTION = 'Max Percentage Value';
export const DOLLARS_CAPTION = '$ Per % Point';

/** Legacy 230. */
export const INVALID_EMPLOYEE_ID_MESSAGE = 'Please enter a valid Employee ID.';
/** Legacy 232. */
export const INVALID_EMPLOYEE_NAME_MESSAGE = 'Please enter a valid Employee Last Name.';
/** Legacy 1035. */
export const RECORD_SAVED_MESSAGE = 'Record saved successfully.';
/** Legacy 1036. */
export const COMM_NOT_PAID_CONFIRM_MESSAGE =
  'Commission will not be paid to this employee. The unsaved changes of the quota amounts and the percentages will be lost. Do you want to continue?';
/** Legacy 10003 (Reset and a new employee with unsaved changes). */
export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
/** Legacy 20001. */
export const CONFLICT_MESSAGE =
  'The sales commission setup of this employee was changed by another user after you opened it. Reload it to see the changes, then try again.';
/** Legacy 1029. */
export const FIRST_OF_MONTH_MESSAGE = 'The Effective Date must be the first day of a month.';
/** Legacy 1037. */
export const DATE_RANGE_MESSAGE = 'Enter a valid date from 01/01/1900 to 06/06/2079.';
/** Legacy 1034. */
export const DUPLICATE_DATE_MESSAGE = 'Another quota row already has this Effective Date.';
/** Legacy 1038. */
export const DUPLICATE_PERCENTAGE_MESSAGE =
  'Duplicate data cannot be inserted in the Quota Percentage. Another row has the same Min Percentage Value, Max Percentage Value and $ Per % Point.';

/** Legacy 1027. */
export function requiredMessage(caption: string): string {
  return `${caption} is required.`;
}

/** Legacy 1030 to 1033. */
export function digitsMessage(caption: string, wholeDigits: number): string {
  return `${caption} must be a number with at most ${wholeDigits} digits before and ${DECIMAL_PLACES} digits after the decimal point.`;
}

const pad = (value: number): string => String(value).padStart(2, '0');

function isoOf(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T00:00:00`;
}

/** "2026-12-15T08:00:00" -> "2026-12-01T00:00:00". */
export function monthStart(value: string): string {
  const date = parseLocalDateTime(value);
  return date ? isoOf(new Date(date.getFullYear(), date.getMonth(), 1)) : '';
}

/** The first day of the month that is `months` after the month of the date. */
export function addMonths(value: string, months: number): string {
  const date = parseLocalDateTime(value);
  return date ? isoOf(new Date(date.getFullYear(), date.getMonth() + months, 1)) : '';
}

/**
 * The Effective Date of a new quota row (legacy btnAd_Click): the first day of the current month, unless a row already
 * has it; then the first day of the month after the latest Effective Date.
 */
export function defaultQuotaEffectiveDate(existingDates: readonly string[], currentMonthStart: string): string {
  const current = monthStart(currentMonthStart);
  const days = existingDates.map((date) => toIsoDate(date)).filter(Boolean);
  if (!days.includes(toIsoDate(current))) return current;
  const latest = [...days].sort().at(-1)!;
  return addMonths(`${latest}T00:00:00`, 1);
}

export function isFirstOfMonth(value: string | null | undefined): boolean {
  return toIsoDate(value).endsWith('-01');
}

export function inDateRange(value: string | null | undefined): boolean {
  const day = toIsoDate(value);
  return !!day && day >= MIN_DATE && day <= MAX_DATE;
}

const NUMBER_TEXT = /^-?(\d*)(?:\.(\d*))?$/;

/** The text of an amount without currency symbols, group separators and blanks. */
function cleanAmount(text: string): string {
  return text.replace(/[$,\s]/g, '');
}

/**
 * True when the text is a number with at most `wholeDigits` digits before and `decimals` digits after the decimal point
 * (leading zeros and trailing decimal zeros do not count; a minus sign is allowed, like the legacy key filter).
 */
export function fitsDigits(text: string | number | null | undefined, wholeDigits: number, decimals = DECIMAL_PLACES): boolean {
  const value = cleanAmount(String(text ?? ''));
  const match = NUMBER_TEXT.exec(value);
  if (!match || !/\d/.test(value)) return false;
  const whole = (match[1] ?? '').replace(/^0+/, '');
  const fraction = (match[2] ?? '').replace(/0+$/, '');
  return whole.length <= wholeDigits && fraction.length <= decimals;
}

/** The number of an amount text ("$1,250.50" -> 1250.5), or null when it is not a number. */
export function parseAmount(text: string | number | null | undefined): number | null {
  const value = cleanAmount(String(text ?? ''));
  if (!NUMBER_TEXT.test(value) || !/\d/.test(value)) return null;
  const number = Number(value);
  return Number.isFinite(number) ? number : null;
}

/** "2026-12-01T00:00:00" -> "12/01/2026" (the legacy grid format). */
export function formatLegacyDate(value: string | null | undefined): string {
  const date = parseLocalDateTime(value);
  return date ? `${pad(date.getMonth() + 1)}/${pad(date.getDate())}/${date.getFullYear()}` : '';
}

const currency = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', minimumFractionDigits: 2, maximumFractionDigits: 2 });
const twoDecimals = new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2, useGrouping: false });

/** The legacy "C" format of Quota Amount: 1000 -> "$1,000.00". */
export function formatCurrency(value: number | null | undefined): string {
  return value === null || value === undefined ? '' : currency.format(value);
}

/** Two decimals, like the decimal(10,2) cells: 50 -> "50.00". */
export function formatTwoDecimals(value: number | null | undefined): string {
  return value === null || value === undefined ? '' : twoDecimals.format(value);
}

export function sameDay(a: string | null | undefined, b: string | null | undefined): boolean {
  return toIsoDate(a) === toIsoDate(b);
}

export function keyOf(row: QuotaPercentageKey): string {
  return `${Number(row.minimumPercentage)}|${Number(row.maximumPercentage)}|${Number(row.dollarsPerPercentagePoint)}`;
}

/** True when the quota row is new or its values differ from the row as read. */
export function quotaChanged(row: QuotaRowState): boolean {
  return !row.saved || !sameDay(row.effectiveDate, row.saved.effectiveDate) || Number(row.quotaAmount) !== Number(row.saved.quotaAmount);
}

/** True when the percentage row is new or its values differ from the row as read. */
export function percentageChanged(row: PercentageRowState): boolean {
  return (
    !row.saved ||
    keyOf(row) !== keyOf(row.saved) ||
    !sameDay(row.effectiveDate, row.saved.effectiveDate)
  );
}
