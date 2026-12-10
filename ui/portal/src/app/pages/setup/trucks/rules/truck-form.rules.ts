import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { Observable, catchError, map, of, tap } from 'rxjs';
import { LookupOption, LookupSource } from '../../../../shared/components/form/lookup-select/lookup-select.component';
import { parseLocalDateTime } from '../../../../shared/utils/format';
import { TruckEmployeeOption } from '../models/trucks.models';

/** smallint columns assigned_truck_num and cap_num (legacy range check 0 to 32767). */
export const MAX_SMALL_NUMBER = 32767;
export const MAX_MILEAGE = 2147483647;
/** Legacy rule: the year is at most two years after the current year. */
export const YEARS_AHEAD = 2;
export const MAX_MAINTENANCE_AMOUNT = 999999.99;
/** Range of the legacy Reg Exp Date picker. */
export const MIN_REGISTRATION_DATE = '1900-01-01';
export const MAX_REGISTRATION_DATE = '2079-06-06';

export const TRUCK_NUMBER_RANGE_MESSAGE = 'Enter an assigned truck number from 1 to 32767.';
export const CAP_NUMBER_RANGE_MESSAGE = 'Enter a cap number from 0 to 32767.';
export const MILEAGE_RANGE_MESSAGE = 'Enter a mileage from 0 to 2147483647.';
export const REGISTRATION_DATE_MESSAGE = 'Enter a registration expiry date from 01/01/1900 to 06/06/2079.';
export const AMOUNT_RANGE_MESSAGE = 'Enter a maintenance amount from 0.00 to 999999.99.';
export const MAINTENANCE_DATE_MESSAGE = 'The maintenance date cannot be later than today.';
export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';

/** The legacy text boxes are upper case and strip the characters < and > (CommonUtility StandardFields). */
export function toLegacyText(value: string, upper = true): string {
  const text = value.replace(/[<>]/g, '');
  return upper ? text.toUpperCase() : text;
}

/** The legacy numeric boxes take digits only. */
export function digitsOnly(value: string): string {
  return value.replace(/\D/g, '');
}

export function trimmedOrNull(value: string | null | undefined): string | null {
  const text = (value ?? '').trim();
  return text ? text : null;
}

/** "" and "0" are empty (the legacy procedure stores 0 as NULL); other text is the number. */
export function numberOrNull(value: string | null | undefined): number | null {
  const text = (value ?? '').trim();
  if (!text) return null;
  const number = Number(text);
  return number === 0 ? null : number;
}

/** Digits within [min, max]; blank passes (the required rule is separate). */
export function digitsRangeValidator(min: number, max: number, key: string): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const text = String(control.value ?? '').trim();
    if (!text) return null;
    const number = Number(text);
    return /^\d+$/.test(text) && number >= min && number <= max ? null : { [key]: true };
  };
}

/** The latest year the legacy screen accepts. */
export function latestYear(today: Date = new Date()): number {
  return today.getFullYear() + YEARS_AHEAD;
}

/** Year: blank or 0 is empty; otherwise 1 to the current year + 2. */
export function yearValidator(today: () => Date = () => new Date()): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const text = String(control.value ?? '').trim();
    if (!text || (/^\d+$/.test(text) && Number(text) === 0)) return null;
    const year = Number(text);
    return /^\d+$/.test(text) && year >= 1 && year <= latestYear(today()) ? null : { yearRange: latestYear(today()) };
  };
}

/** A date value ("yyyy-MM-ddT00:00:00") within the legacy picker range. */
export function registrationDateValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value as string | null;
    if (!value) return null;
    const day = value.slice(0, 10);
    return day >= MIN_REGISTRATION_DATE && day <= MAX_REGISTRATION_DATE ? null : { registrationRange: true };
  };
}

/** Legacy currency cell: 6 whole digits and 2 decimals, not negative. Blank passes (it is saved as 0.00). */
export function amountValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const text = String(control.value ?? '').trim();
    if (!text) return null;
    return /^\d{0,6}(\.\d{0,2})?$/.test(text) && Number(text) <= MAX_MAINTENANCE_AMOUNT ? null : { amountRange: true };
  };
}

/** Maint Date: not later than today (legacy message 551). */
export function notAfterTodayValidator(today: () => Date = () => new Date()): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value as string | null;
    if (!value) return null;
    return value.slice(0, 10) > isoDay(today()) ? { futureDate: true } : null;
  };
}

/** "yyyy-MM-dd" of a local date. */
export function isoDay(date: Date): string {
  const pad = (n: number): string => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/** "2026-12-01T15:30:00.997" -> "12/01/2026" (the legacy grid's MM/dd/yyyy). */
export function formatLegacyDate(value: string | null | undefined): string {
  const date = parseLocalDateTime(value);
  if (!date) return '';
  const pad = (n: number): string => String(n).padStart(2, '0');
  return `${pad(date.getMonth() + 1)}/${pad(date.getDate())}/${date.getFullYear()}`;
}

/** "{Last}, {First}". */
export function personName(last: string | null | undefined, first: string | null | undefined): string {
  return [last?.trim(), first?.trim()].filter(Boolean).join(', ');
}

/** The dropdown text of an employee: name, type and state, and the truck the employee already has. */
export function employeeLabel(employee: TruckEmployeeOption): string {
  const details = [employee.employeeTypeCode?.trim(), employee.state?.trim()].filter(Boolean).join(', ');
  let label = personName(employee.lastName, employee.firstName) || String(employee.employeeId);
  if (details) label += ` (${details})`;
  if (employee.assignedTruckNumber) label += ` - Truck ${employee.assignedTruckNumber}`;
  if ((employee.activeIndicator ?? '').trim().toUpperCase() === 'N') label += ' - inactive';
  return label;
}

export function employeeOption(employee: TruckEmployeeOption): LookupOption {
  return { value: employee.employeeId, label: employeeLabel(employee) };
}

/**
 * Lookup source of the employee dropdowns (searched on the server, at most 50 rows). Every employee it shows is kept
 * in `known`, so the screen can read the truck of the employee that was picked.
 */
export function employeeLookupSource(
  search: (term: string) => Observable<TruckEmployeeOption[]>,
  find: (employeeId: number) => Observable<TruckEmployeeOption>,
  known: Map<number, TruckEmployeeOption>,
): LookupSource {
  return {
    search: (term: string) =>
      search(term).pipe(
        tap((rows) => rows.forEach((row) => known.set(row.employeeId, row))),
        map((rows) => rows.map(employeeOption)),
      ),
    resolve: (value: string | number) => {
      const employeeId = Number(value);
      const cached = known.get(employeeId);
      if (cached) return of(employeeOption(cached));
      return find(employeeId).pipe(
        tap((row) => known.set(row.employeeId, row)),
        map(employeeOption),
        catchError(() => of({ value: employeeId, label: String(employeeId) })),
      );
    },
  };
}
