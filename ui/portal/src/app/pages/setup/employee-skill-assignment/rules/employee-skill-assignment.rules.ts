import { toIsoDate } from '../../../../shared/utils/format';

/** Legacy message 844 with "End Date" and "Start Date". */
export const END_BEFORE_START_MESSAGE = 'End Date should be greater than Start Date.';
/** Legacy message 20000 with "add" or "delete". */
export const SELECT_ROW_TO_ADD_MESSAGE = 'Please select row to add';
export const SELECT_ROW_TO_DELETE_MESSAGE = 'Please select row to delete';
/** Legacy message 528. */
export const ENTER_EMPLOYEE_ID_MESSAGE = 'Please Enter Employee ID.';
/** Legacy message 11030. */
export const ALREADY_ADDED_MESSAGE = 'The highlighted skills have already been added';
/** Legacy message 7003. */
export const SAVED_MESSAGE = 'Successfully saved changes.';
/** Legacy message 1076 style text for a missing skill. */
export const SELECT_SKILL_MESSAGE = 'Employee Skill is required.';

/** smalldatetime range of the start and end date columns. */
export const MIN_DATE = '1900-01-01';
export const MAX_DATE = '2079-06-06';

/** The legacy default proficiency of the Add pop-up ("1.0"). */
export const DEFAULT_PROFICIENCY = 1;

/** "2026-05-01" (a date input) to the API value "2026-05-01T00:00:00"; blank is null. */
export function toApiDate(value: string | null | undefined): string | null {
  const text = (value ?? '').trim();
  if (!text) return null;
  const date = toIsoDate(text);
  return date ? `${date}T00:00:00` : null;
}

/** The message of a start/end pair, or null when it is fine (equal dates are fine, like the legacy check). */
export function dateRangeError(start: string | null | undefined, end: string | null | undefined): string | null {
  const from = toIsoDate(start);
  const to = toIsoDate(end);
  return from && to && from > to ? END_BEFORE_START_MESSAGE : null;
}

/** The message of one date outside the smalldatetime range, or null. */
export function dateLimitError(value: string | null | undefined): string | null {
  const date = toIsoDate(value);
  return date && (date < MIN_DATE || date > MAX_DATE) ? 'Enter a date between 01/01/1900 and 06/06/2079.' : null;
}

/** "1.0" style text of a proficiency. */
export function proficiencyText(value: number | null | undefined): string {
  return value === null || value === undefined ? '' : value.toFixed(1);
}

/** The key of one assignment in selections. */
export function assignmentKey(employeeId: number, skillCode: string): string {
  return `${employeeId}|${skillCode.trim()}`;
}
