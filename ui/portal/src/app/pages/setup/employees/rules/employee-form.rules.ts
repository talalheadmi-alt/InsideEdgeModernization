import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { parseLocalDateTime, toIsoDate } from '../../../../shared/utils/format';
import { EmployeeDto, EmploymentTypeLookup } from '../models/employees.models';

/** Field rules of the legacy Employee form (EmployeeProfile.cs), mirrored from the API (EmployeeRules, EmployeeValidators). */

/** The technician employee type: its employment types are TECH ones, every other type gets the OFFICE ones. */
export const TECHNICIAN = 'TECH';
/** GPS source "None", the default of a new employee and after a change of the employee type. */
export const NO_GPS_SOURCE = 'N';
/** GPS source "Vehicle": only for an employee with an assigned truck. */
export const VEHICLE_GPS_SOURCE = 'V';

/** Characters the legacy LAN ID text box refuses. */
export const LAN_ID_INVALID_CHARACTERS = '!"#$%&\'()*+,/:;<=>?@[\\]^`{|}~';
/** Characters the legacy Payroll ID text box removes as they are typed (RemoveSpecialChar Alphanumeric). */
export const PAYROLL_ID_INVALID_CHARACTERS = '~`!@#$%^&*()-_+={[}]\\|:;\'",<.>/?';

export const LAN_ID_MESSAGE = 'The LAN ID can contain letters, digits, spaces, hyphens (-), periods (.) and underscores (_) only.';
export const PAYROLL_ID_MESSAGE = 'The Payroll ID can contain letters, digits and spaces only.';
export const EMAIL_LIST_MESSAGE = 'Enter valid email addresses separated by commas.';
/** Legacy 844 (INVALID_DATE: Term Date, Hire Date). */
export const TERM_BEFORE_HIRE_MESSAGE = 'The Term Date cannot be earlier than the Hire Date.';
/** Legacy 5033: the smalldatetime range of the date columns. */
export const DATE_RANGE_MESSAGE = 'Enter a date from 01/01/1900 to 06/06/2079.';
export const MIN_DATE = '1900-01-01';
export const MAX_DATE = '2079-06-06';
/** Legacy 8020 (REASON_CODE). */
export const REASON_COMMENTS_MESSAGE = 'The selected Reason Code requires Reason Comments.';
export const EMPLOYMENT_TYPE_MISMATCH_MESSAGE = 'Select an employment type that fits the employee type and the Consultant setting.';
/** The legacy search text box allows ten characters. */
export const SEARCH_MAX_LENGTH = 10;
/** Legacy 814 (VALID_EMP_ID). */
export const EMPLOYEE_ID_MESSAGE = 'Enter a valid Employee ID.';

export function same(left: string | null | undefined, right: string | null | undefined): boolean {
  return (left ?? '').trim().toUpperCase() === (right ?? '').trim().toUpperCase();
}

export function isLanId(value: string | null | undefined): boolean {
  return !Array.from(value ?? '').some((char) => LAN_ID_INVALID_CHARACTERS.includes(char));
}

/** The Payroll ID without the characters the legacy text box removes. */
export function cleanPayrollId(value: string | null | undefined): string {
  return Array.from(value ?? '')
    .filter((char) => !PAYROLL_ID_INVALID_CHARACTERS.includes(char))
    .join('');
}

/**
 * The legacy Employment Type list: types whose consultant_ind is the Consultant setting and whose employment_type_ind
 * is ALL, or TECH for a technician and OFFICE for every other employee type. Nothing without an employee type.
 */
export function employmentTypeFits(type: EmploymentTypeLookup, employeeTypeCode: string | null | undefined, consultant: string | null | undefined): boolean {
  if (!(employeeTypeCode ?? '').trim()) return false;
  const group = same(employeeTypeCode, TECHNICIAN) ? TECHNICIAN : 'OFFICE';
  const indicator = type.employmentTypeIndicator ?? '';
  return same(type.consultantIndicator, consultant === 'Y' ? 'Y' : 'N') && (same(indicator, 'ALL') || same(indicator, group));
}

export function employmentTypeChoices(
  types: EmploymentTypeLookup[],
  employeeTypeCode: string | null | undefined,
  consultant: string | null | undefined,
): EmploymentTypeLookup[] {
  return types.filter((type) => employmentTypeFits(type, employeeTypeCode, consultant));
}

/** The values of the form the reason code depends on. */
export interface TrackedValues {
  employeeTypeCode: string;
  employmentTypeCode: string;
  hireDate: string | null;
  termDate: string | null;
  consultantIndicator: string;
  activeIndicator: string;
}

/** Same day (or both blank) for "2026-12-09T00:00:00" and "2026-12-09T15:30:00". */
export function sameDay(left: string | null | undefined, right: string | null | undefined): boolean {
  return toIsoDate(left ?? null) === toIsoDate(right ?? null);
}

/**
 * The captions of the changed fields that need a reason code (legacy EnableReasonCode / IsDisable): the employee
 * type, hire date, term date, consultant, active and employment type. Dates compare by day.
 */
export function changesNeedingReason(stored: EmployeeDto, values: TrackedValues): string[] {
  const changes: string[] = [];
  if (!same(stored.employeeTypeCode, values.employeeTypeCode)) changes.push('Employee Type');
  if (!sameDay(stored.hireDate, values.hireDate)) changes.push('Hire Date');
  if (!sameDay(stored.termDate, values.termDate)) changes.push('Term Date');
  if (!same(stored.consultantIndicator, values.consultantIndicator)) changes.push('Consultant');
  if (!same(stored.activeIndicator, values.activeIndicator)) changes.push('Active');
  if (!same(stored.employmentTypeCode, values.employmentTypeCode)) changes.push('Employment Type');
  return changes;
}

/** Today as the form value of a date ("2026-12-09T00:00:00"). */
export function todayValue(now: Date = new Date()): string {
  const pad = (n: number): string => String(n).padStart(2, '0');
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}T00:00:00`;
}

/** "2026-12-09T00:00:00" -> "12/09/2026" (the legacy MM/dd/yyyy date boxes). */
export function formatShortDate(value: string | null | undefined): string {
  const date = parseLocalDateTime(value);
  if (!date) return '';
  const pad = (n: number): string => String(n).padStart(2, '0');
  return `${pad(date.getMonth() + 1)}/${pad(date.getDate())}/${date.getFullYear()}`;
}

/** "{id} - {Last}, {First}". */
export function employeeLabel(employee: { employeeId: number; lastName?: string | null; firstName?: string | null }): string {
  const name = [employee.lastName?.trim(), employee.firstName?.trim()].filter(Boolean).join(', ');
  return name ? `${employee.employeeId} - ${name}` : String(employee.employeeId);
}

/** Validator: no character of the legacy LAN ID text box's refused list. */
export function lanIdValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => (isLanId(String(control.value ?? '')) ? null : { lanId: true });
}

/** Validator: a date inside the smalldatetime range (blank is checked separately). */
export function dateRangeValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const day = toIsoDate(control.value as string | null);
    return !day || (day >= MIN_DATE && day <= MAX_DATE) ? null : { dateRange: true };
  };
}

/** Validator: no "<" or ">" (the legacy TAlphanumericTextBox InvalidChars of the names, company and address). */
export function noAngleBracketsValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => (/[<>]/.test(String(control.value ?? '')) ? { angleBrackets: true } : null);
}
