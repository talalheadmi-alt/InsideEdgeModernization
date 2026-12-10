import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { toIsoDate } from '../../../../shared/utils/format';
import { ShiftTemplateRow, TemplateEditable } from '../models/shift-templates.models';

/** The legacy texts of EmpShiftTemplate.cs and ShiftTemplatePopUp.cs (literals, no message numbers). */
export const START_TIME_INVALID_MESSAGE = 'Invalid Start Time';
export const END_TIME_INVALID_MESSAGE = 'Invalid End Time';
export const END_TIME_BEFORE_START_MESSAGE = 'End Time should be greater than Start Time';
export const START_DATE_INVALID_MESSAGE = 'Invalid Scheduled Start Date';
export const END_DATE_INVALID_MESSAGE = 'Invalid Scheduled End Date';
export const END_DATE_BEFORE_START_MESSAGE = 'Scheduled End Date should be greater than Scheduled Start Date';
export const START_DATE_BEFORE_TODAY_MESSAGE = 'Scheduled Start Date cannot be less than today';
export const RECURRENCE_REQUIRED_MESSAGE = 'Recurrence cannot be empty';
export const OVERLAP_MESSAGE = 'Duplicate recurrence row not allowed for given time period';
export const PARAMETER_REQUIRED_MESSAGE = 'Please add and save Shift Parameter before adding new template';
export const NEW_START_REQUIRED_MESSAGE = 'Please enter Start Date';
export const NEW_START_BEFORE_TODAY_MESSAGE = 'Please enter Start Date >= Today';
export const NEW_END_REQUIRED_MESSAGE = 'Please enter End Date';
export const NEW_END_NOT_AFTER_START_MESSAGE = 'Please enter End Date > Start Date';
export const NO_RECURRENCE_MESSAGE = 'Select at least one recurrence.';
export const CURRENT_TEMPLATE_NOTE = 'Existing template will be made invalid a day before selected New Start Date';
/** Legacy "Successfully Saved Changes". */
export const SAVED_MESSAGE = 'Successfully saved changes.';
export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';

/** The Shift Parameter hours boxes stop at 24 and its cost boxes at 9999.99; the template columns are decimal(7,2). */
export const MAX_PARAMETER_HOURS = 24;
export const MAX_PARAMETER_COST = 9999.99;
export const MAX_COLUMN_VALUE = 99999.99;
/** smalldatetime range of the template dates. */
export const MIN_DATE = '1900-01-01';
export const MAX_DATE = '2079-06-06';

const TIME = /^\s*(\d{1,2}):(\d{2})\s*$/;

/** "8:05" or "08:05" as "08:05"; null when the text is not a time of the 24-hour clock (the legacy "##:##" box). */
export function normalizeTime(value: string | null | undefined): string | null {
  const match = TIME.exec(value ?? '');
  if (!match) return null;
  const hours = Number(match[1]);
  const minutes = Number(match[2]);
  return hours <= 23 && minutes <= 59 ? `${String(hours).padStart(2, '0')}:${String(minutes).padStart(2, '0')}` : null;
}

/** Legacy DatePeriod with the end dates included: the periods share at least one day. A missing end never ends. */
export function overlaps(start: string, end: string | null | undefined, otherStart: string, otherEnd: string | null | undefined): boolean {
  const first = toIsoDate(start);
  const last = toIsoDate(end) || '9999-12-31';
  const otherFirst = toIsoDate(otherStart);
  const otherLast = toIsoDate(otherEnd) || '9999-12-31';
  if (!first || !otherFirst || first > last || otherFirst > otherLast) return false;
  return first <= otherLast && last >= otherFirst;
}

/** Legacy EnableDisableTemplateRow (the server sends the same value with each row). */
export function editableOf(start: string, end: string | null | undefined, today: string): TemplateEditable {
  const first = toIsoDate(start);
  const last = toIsoDate(end) || '9999-12-31';
  const day = toIsoDate(today);
  if (first < day && last > day) return 'Limited';
  return last < day ? 'None' : 'All';
}

/** Legacy "Display Current Template": the rows that end today or later. */
export function isCurrentOrFuture(row: Pick<ShiftTemplateRow, 'endDate'>, today: string): boolean {
  const last = toIsoDate(row.endDate);
  return !last || last >= toIsoDate(today);
}

/** Legacy AddTemplate: a template is valid today when it started before today and ends after today. */
export function hasCurrentTemplate(rows: readonly ShiftTemplateRow[], today: string): boolean {
  return rows.some((row) => editableOf(row.startDate, row.endDate, today) === 'Limited');
}

/** "2026-05-01" (a date input) to the API value "2026-05-01T00:00:00"; blank is null. */
export function toApiDate(value: string | null | undefined): string | null {
  const date = toIsoDate(value);
  return date ? `${date}T00:00:00` : null;
}

/** "1.5" as "1.50" (the legacy N2 and C2 columns). */
export function amountText(value: unknown): string {
  const number = typeof value === 'number' ? value : Number(value);
  return value === null || value === undefined || value === '' || !Number.isFinite(number) ? '' : number.toFixed(2);
}

/** The message of an hours or cost value, or null: required, 0 or more (legacy), at most the limit. */
export function amountError(value: unknown, caption: string, maximum: number): string | null {
  if (value === null || value === undefined || value === '') return `${caption} is required.`;
  const number = Number(value);
  if (!Number.isFinite(number)) return `${caption} is required.`;
  if (number < 0) return `${caption} should be greater or equal to 0`;
  return number > maximum ? `${caption} should be ${maximum} or less.` : null;
}

/** The message of a start and end time pair: null when both are valid and the end is not before the start. */
export function timeErrors(start: string | null | undefined, end: string | null | undefined): { start: string | null; end: string | null } {
  const from = normalizeTime(start);
  const to = normalizeTime(end);
  return {
    start: from ? null : START_TIME_INVALID_MESSAGE,
    end: !to ? END_TIME_INVALID_MESSAGE : from && to < from ? END_TIME_BEFORE_START_MESSAGE : null,
  };
}

/** A control validator for an hours or cost value (the message is in the "amount" error). */
export function amountValidator(caption: string, maximum: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const message = amountError(control.value, caption, maximum);
    return message ? { amount: message } : null;
  };
}

/** The message of a date outside the smalldatetime range, or null. */
export function dateLimitError(value: string | null | undefined): string | null {
  const date = toIsoDate(value);
  return date && (date < MIN_DATE || date > MAX_DATE) ? 'Enter a date between 01/01/1900 and 06/06/2079.' : null;
}
