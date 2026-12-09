import { parseLocalDateTime } from '../../../../shared/utils/format';
import { matchesMask } from '../../../../shared/utils/input-mask';
import { CountryLookup, EmployeeLookup } from '../models/warehouses.models';

/** Value of the "NONE" option of the Employee, Parent Warehouse and State dropdowns. */
export const NONE = 'NONE';

export const ANGLE_BRACKETS_MESSAGE = 'Do not use the characters < or >.';

export function hasAngleBrackets(value: unknown): boolean {
  return typeof value === 'string' && /[<>]/.test(value);
}

/**
 * Phone numbers fill the country phone mask (legacy MaskCompleted): "(000) 000-0000" needs ten digits, the optional
 * "9999999999999999999" of most countries accepts up to 19. Separators are optional. Blank is not checked here.
 */
export function phoneMatchesMask(value: string, mask: string | null | undefined): boolean {
  return matchesMask(value, mask);
}

/** Zip codes fill the country zip mask ("00000-9999" accepts 12345 and 12345-6789). Blank is not checked here. */
export function zipMatchesMask(value: string, mask: string | null | undefined): boolean {
  return matchesMask(value, mask);
}

export function isTechnician(rows: EmployeeLookup[], empId: number): boolean {
  return rows.some((row) => row.empId === empId && row.empTypeCd?.trim().toUpperCase() === 'TECH');
}

/** One option per employee (the lookup has a row per employee type), TECH rows only when asked. */
export function employeeOptions(rows: EmployeeLookup[], techOnly: boolean): { value: string; label: string }[] {
  const seen = new Set<number>();
  const options: { value: string; label: string }[] = [];
  for (const row of rows) {
    if (seen.has(row.empId)) continue;
    if (techOnly && !isTechnician(rows, row.empId)) continue;
    seen.add(row.empId);
    options.push({ value: String(row.empId), label: `${row.empId} - ${row.empName}` });
  }
  return options;
}

export function countryOf(countries: CountryLookup[], code: string | null | undefined): CountryLookup | undefined {
  return countries.find((country) => country.countryCode.trim().toUpperCase() === (code ?? '').trim().toUpperCase());
}

/** The country selected for a new warehouse: the US row of the lookup (by code, then by name), else the first one. */
export function defaultCountry(countries: CountryLookup[]): string {
  const us =
    countryOf(countries, 'US') ??
    countryOf(countries, 'USA') ??
    countries.find((country) => /^united states/i.test(country.countryName ?? ''));
  return us?.countryCode ?? countries[0]?.countryCode ?? '';
}

export interface WarehouseRuleValues {
  whseId: number | null;
  empId: string;
  parentWhseId: string;
  testroomInd: string;
  depotInd: string;
  depotAllowed: boolean;
}

/** Cross-field rules (mirroring the server), as a message per field name. */
export function evaluateRules(values: WarehouseRuleValues): Record<string, string> {
  const errors: Record<string, string> = {};
  const depot = values.depotInd === 'Y';
  const testroom = values.testroomInd === 'Y';
  const hasParent = values.parentWhseId !== NONE && values.parentWhseId !== '';
  const hasEmployee = values.empId !== NONE && values.empId !== '';

  if (depot && testroom) errors['depotInd'] = 'A warehouse cannot be both a Depot and a Test Room.';
  else if (depot && !hasEmployee) errors['depotInd'] = 'A Depot warehouse requires an employee.';
  else if (depot && hasParent) errors['depotInd'] = 'A Depot warehouse cannot have a parent warehouse.';
  else if (depot && !values.depotAllowed) errors['depotInd'] = 'A Depot warehouse requires a technician (TECH) employee.';
  if (testroom && !hasParent) errors['testroomInd'] = 'A Test Room warehouse requires a parent warehouse.';
  if (hasParent && values.whseId !== null && Number(values.parentWhseId) === values.whseId) {
    errors['parentWhseId'] = 'A warehouse cannot be its own parent.';
  }
  return errors;
}

/** "2024-12-25T14:05:00" -> "12/25/2024 02:05 PM". */
export function formatLegacyDateTime(value: string | null | undefined): string {
  const date = parseLocalDateTime(value);
  if (!date) return '';
  const pad = (n: number): string => String(n).padStart(2, '0');
  const hours = date.getHours();
  return `${pad(date.getMonth() + 1)}/${pad(date.getDate())}/${date.getFullYear()} ${pad(hours % 12 || 12)}:${pad(date.getMinutes())} ${hours < 12 ? 'AM' : 'PM'}`;
}
