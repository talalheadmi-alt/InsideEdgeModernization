import { formatToMask, matchesMask, maskPlaceholder } from '../../../../shared/utils/input-mask';
import {
  UnassignedColumn,
  UnassignedOperator,
  ZipAction,
  ZipAssignOption,
  ZipCodeCandidate,
  ZipCodeFilter,
  ZipCodeSelection,
  ZipCountry,
} from '../models/zip-code-assignment.models';

/** The rules and captions of the legacy Technician Area Assignment screen (TechnicianAreaAssign.cs and UnassingnedZipcode.cs). */

export interface Option<T extends string> {
  value: T;
  label: string;
}

/** Legacy cmbCountry: "USA" and "Canada", USA first. */
export const COUNTRY_OPTIONS: Option<ZipCountry>[] = [
  { value: 'US', label: 'USA' },
  { value: 'CA', label: 'Canada' },
];

/** Legacy drdOptions; the empty first entry shows the zip codes of the technician. */
export const ACTION_OPTIONS: Option<ZipAction>[] = [
  { value: '', label: '(None)' },
  { value: 'assign', label: 'Assign Zipcodes' },
  { value: 'reassign', label: 'Reassign Zipcodes' },
  { value: 'eraseAll', label: 'Erase Entire Assignment' },
  { value: 'erasePortion', label: 'Erase Portion Of Assignment' },
];

/** country.zip_mask of US and CA: the masks of the legacy ZipCode From and Thru boxes. */
export const ZIP_MASKS: Readonly<Record<ZipCountry, string>> = { US: '00000-9999', CA: 'L0L 0L0' };

/** Legacy cmbAssignOptions, filled by the country. */
export function assignOptionsFor(country: ZipCountry): Option<ZipAssignOption>[] {
  return country === 'US'
    ? [
        { value: 'state', label: 'By State' },
        { value: 'areaCode', label: 'By Area Code' },
        { value: 'county', label: 'By County' },
        { value: 'city', label: 'By City' },
        { value: 'zipCodeBlock', label: 'By ZipCode Block' },
      ]
    : [
        { value: 'state', label: 'By Province' },
        { value: 'areaCode', label: 'By Area Code' },
        { value: 'city', label: 'By Municipality' },
        { value: 'zipCodeBlock', label: 'By ZipCode Block' },
      ];
}

/** "State" for USA, "Province" for Canada. */
export function stateCaption(country: ZipCountry): string {
  return country === 'CA' ? 'Province' : 'State';
}

/** The caption of the middle list (legacy grpMiddle): Area Code, County, City or Municipality. */
export function valueCaption(option: ZipAssignOption, country: ZipCountry): string {
  switch (option) {
    case 'areaCode':
      return 'Area Code';
    case 'county':
      return 'County';
    case 'city':
      return country === 'CA' ? 'Municipality' : 'City';
    default:
      return stateCaption(country);
  }
}

/** The caption of the selection list (legacy grpSelectedArea). */
export function selectedCaption(option: ZipAssignOption, country: ZipCountry): string {
  if (option === 'state') return country === 'CA' ? 'Selected Province' : 'Selected States';
  return `Selected ${valueCaption(option, country)}`;
}

/** By State and By Province take several states; the other options one state and its values. */
export function takesSeveralStates(option: ZipAssignOption): boolean {
  return option === 'state';
}

/** Zip codes without the separators of the mask, in upper case ("m5v 3l9" gives "M5V3L9"). */
export function normalizeZip(value: string | null | undefined): string {
  return (value ?? '').replace(/[\s-]/g, '').toUpperCase();
}

/** The characters the legacy ZipCode boxes accept while typing: digits for USA, letters and digits for Canada (upper case). */
export function cleanZipInput(value: string, country: ZipCountry): string {
  const upper = value.toUpperCase();
  return country === 'US' ? upper.replace(/[^0-9-]/g, '').slice(0, 10) : upper.replace(/[^A-Z0-9 ]/g, '').slice(0, 7);
}

/** The value in the shape of the zip mask once complete ("750011234" gives "75001-1234", "m5v3l9" gives "M5V 3L9"). */
export function formatZip(value: string, country: ZipCountry): string {
  const mask = ZIP_MASKS[country];
  return matchesMask(value, mask) ? formatToMask(normalizeZip(value), mask) : value;
}

export function zipPlaceholder(country: ZipCountry): string {
  return maskPlaceholder(ZIP_MASKS[country]);
}

export const PLEASE_SELECT = (caption: string): string => `Please select ${caption}.`;
export const ZIP_REQUIRED = (caption: string): string => `${caption} is required.`;
export const ZIP_FORMAT = (caption: string, mask: string): string => `${caption} must match the zip code format ${mask}.`;
export const ZIP_RANGE_MESSAGE = 'Zipcode From cannot be greater than Zipcode Thru.';
export const NO_ZIP_CODES_FOUND_MESSAGE = 'No zip codes found for the selected criteria.';
export const SELECT_ZIP_CODES_MESSAGE = 'Select the zip codes to assign: tick Reassign(Y/N) or use Select All.';
export const SELECT_REASSIGN_TO_MESSAGE = 'Select the technician to reassign the zip codes to.';
export const CONCURRENCY_MESSAGE = 'The zip codes were changed by another user. The list was reloaded; try again.';
export const NO_UNASSIGNED_PERMISSION_MESSAGE = 'You do not have permission to open Unassigned Zip.';
export const INVALID_TECHNICIAN_MESSAGE = 'Please enter a valid Employee Id: an active technician.';

/** Legacy 829: the technician has no zip codes in the country. */
export const notAssignedMessage = (name: string): string => `No zip codes are assigned to ${name}.`;
/** Legacy 830. */
export const cannotReassignMessage = (name: string): string => `${name} has no assigned zip codes to reassign.`;
/** Legacy 831. */
export const CANNOT_ERASE_MESSAGE = 'There are no assigned zip codes to erase for this selection.';
/** Legacy 841. */
export const assignedMessage = (name: string): string => `The zip codes are assigned to ${name}.`;
/** Legacy 842. */
export const reassignedMessage = (from: string, to: string): string => `The zip codes of ${from} are reassigned to ${to}.`;
/** Legacy 832. */
export const erasedAllMessage = (name: string): string => `The entire assignment of ${name} is erased.`;
/** Legacy 833. */
export const erasedPortionMessage = (name: string): string => `The selected portion of the assignment of ${name} is erased.`;

/**
 * Legacy ValidateSelection: the first missing choice of the Assignment Option (8030 "Please select ..."), or a ZipCode
 * block whose From or Thru is empty (837), does not fit the zip mask, or (USA only) has From after Thru (838). Null when valid.
 */
export function selectionError(filter: ZipCodeFilter): string | null {
  const country = filter.country;
  const option = filter.option ?? 'state';
  if (option === 'zipCodeBlock') {
    const mask = ZIP_MASKS[country];
    const from = normalizeZip(filter.zipFrom);
    const thru = normalizeZip(filter.zipThru);
    if (!from) return ZIP_REQUIRED('Zipcode From');
    if (!thru) return ZIP_REQUIRED('Zipcode Thru');
    if (!matchesMask(from, mask)) return ZIP_FORMAT('Zipcode From', mask);
    if (!matchesMask(thru, mask)) return ZIP_FORMAT('Zipcode Thru', mask);
    if (country === 'US' && from.slice(0, 5) > thru.slice(0, 5)) return ZIP_RANGE_MESSAGE;
    return null;
  }
  if (!filter.states?.length) return PLEASE_SELECT(stateCaption(country));
  const values = option === 'areaCode' ? filter.areaCodes : option === 'county' ? filter.counties : option === 'city' ? filter.cities : undefined;
  if (option !== 'state' && !values?.length) return PLEASE_SELECT(valueCaption(option, country));
  return null;
}

/** The filter of the lists as the API takes it: only the values of the option, zip codes without separators. */
export function buildFilter(
  country: ZipCountry,
  option: ZipAssignOption,
  states: readonly string[],
  values: readonly string[],
  zipFrom: string,
  zipThru: string,
): ZipCodeFilter {
  const filter: ZipCodeFilter = { country, option };
  if (option === 'zipCodeBlock') {
    filter.zipFrom = normalizeZip(zipFrom);
    filter.zipThru = normalizeZip(zipThru);
    return filter;
  }
  filter.states = [...states];
  if (option === 'areaCode') filter.areaCodes = [...values];
  if (option === 'county') filter.counties = [...values];
  if (option === 'city') filter.cities = [...values];
  return filter;
}

/** The identity of a ticked row: the zip code row and the employee it was read with. */
export function selectionKey(row: { zip: string; state: string; fips?: string | null; employeeId?: number | null }): string {
  return `${row.zip.trim()}|${row.state.trim()}|${(row.fips ?? '').trim()}|${row.employeeId ?? ''}`;
}

export function toSelection(row: ZipCodeCandidate): ZipCodeSelection {
  return { zip: row.zip.trim(), state: row.state.trim(), fips: row.fips?.trim() || null, employeeId: row.employeeId ?? null };
}

/** "10154 - DOE, JOHN". */
export function technicianLabel(technician: { employeeId: number; employeeName: string }): string {
  return `${technician.employeeId} - ${technician.employeeName}`;
}

/** The employee id at the start of a technician label or a typed id ("10154 - DOE, JOHN" gives 10154). */
export function technicianIdOf(text: string): number | null {
  const match = /^\s*(\d{1,9})\s*(?:-.*)?$/.exec(text);
  return match ? Number(match[1]) : null;
}

// ---- Unassigned Zip popup ----

/** Legacy cmbColumn of the Unassigned Zip Code filter. */
export function unassignedColumnsFor(country: ZipCountry): Option<UnassignedColumn>[] {
  return country === 'US'
    ? [
        { value: 'all', label: 'All Column' },
        { value: 'zip', label: 'ZipCode' },
        { value: 'zone', label: 'Zone' },
        { value: 'fips', label: 'Fips' },
        { value: 'state', label: 'State' },
        { value: 'areaCode', label: 'Area Code' },
      ]
    : [
        { value: 'all', label: 'All Column' },
        { value: 'zip', label: 'ZipCode' },
        { value: 'state', label: 'Province' },
        { value: 'city', label: 'City' },
        { value: 'areaCode', label: 'Area Code' },
      ];
}

/** Legacy cmbOperator. */
export const UNASSIGNED_OPERATORS: Option<UnassignedOperator>[] = [
  { value: 'eq', label: 'Equals' },
  { value: 'gt', label: 'Greater Than' },
  { value: 'lt', label: 'Less Than' },
  { value: 'ge', label: '> Than or Equal' },
  { value: 'le', label: '< Than or Equal' },
  { value: 'ne', label: "Doesn't Equal" },
];

/** The legacy Value box takes 25 characters. */
export const FILTER_VALUE_MAX_LENGTH = 25;

/** The legacy filter check (CheckRequiredFields of grpFilter): Column, and unless "All Column" an Operator and a Value; Zone is a number. */
export function unassignedFilterError(column: string, operator: string, value: string): string | null {
  if (!column) return 'Column is required.';
  if (column === 'all') return null;
  if (!operator) return 'Operator is required.';
  if (!value.trim()) return 'Value is required.';
  if (column === 'zone' && !/^\d+$/.test(value.trim())) return 'Zone must be a whole number.';
  return null;
}

export const UNASSIGNED_NOT_FOUND_MESSAGE = 'No unassigned zip codes found.';
export const UNASSIGNED_SAVED_MESSAGE = 'The zip codes are assigned.';
export const UNASSIGNED_EXPORTED_MESSAGE = 'Unassign Zip Code is exported.';
export const UNASSIGNED_NO_DATA_MESSAGE = 'There is no Unassign Zip Code to export.';
export const ASSIGN_REQUIRED_MESSAGE = 'Select a technician in the Assign column of the zip codes to save.';

/** Comma-separated values with quotes where needed (Excel opens it). */
export function toCsv(headers: readonly string[], rows: readonly (readonly unknown[])[]): string {
  const cell = (value: unknown): string => {
    const text = value === null || value === undefined ? '' : String(value);
    return /[",\r\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text;
  };
  return [headers, ...rows].map((line) => line.map(cell).join(',')).join('\r\n');
}

/** Legacy export name: Unassign_ZipCode_MM-dd-yyyy-hh-mm-ss. */
export function exportFileName(now: Date): string {
  const two = (n: number): string => String(n).padStart(2, '0');
  const hours = now.getHours() % 12 || 12;
  return `Unassign_ZipCode_${two(now.getMonth() + 1)}-${two(now.getDate())}-${now.getFullYear()}-${two(hours)}-${two(now.getMinutes())}-${two(now.getSeconds())}.csv`;
}
