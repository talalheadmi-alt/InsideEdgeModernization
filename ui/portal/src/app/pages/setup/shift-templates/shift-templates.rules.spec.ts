import { ShiftTemplateRow } from './shift-templates.models';
import {
  END_TIME_BEFORE_START_MESSAGE,
  END_TIME_INVALID_MESSAGE,
  START_TIME_INVALID_MESSAGE,
  amountError,
  amountText,
  dateLimitError,
  editableOf,
  hasCurrentTemplate,
  isCurrentOrFuture,
  normalizeTime,
  overlaps,
  timeErrors,
  toApiDate,
} from './shift-templates.rules';

const TODAY = '2026-03-10T00:00:00';

function row(startDate: string, endDate: string | null): ShiftTemplateRow {
  return {
    templateId: 1,
    employeeId: 7,
    startDate,
    endDate,
    recurrence: 'MON',
    startTime: '08:00',
    endTime: '17:00',
    travelToHours: 0,
    travelFromHours: 0,
    travelMaxHours: 0,
    snapTimeHours: 0,
    costPerKm: 0,
    costPerHour: 0,
    costOvertime: 0,
    alternateTravelToHours: 0,
    overtimeHours: 0,
    lastUpdateUserId: 1,
    lastUpdateDate: TODAY,
    rowVersion: 'AAAA',
    editable: 'All',
  };
}

describe('shift template rules', () => {
  it('reads a time of the 24-hour clock as HH:MM, like the legacy "##:##" box', () => {
    expect(normalizeTime('8:05')).toBe('08:05');
    expect(normalizeTime(' 17:30 ')).toBe('17:30');
    expect(normalizeTime('00:00')).toBe('00:00');
    expect(normalizeTime('23:59')).toBe('23:59');
    expect(normalizeTime('24:00')).toBeNull();
    expect(normalizeTime('07:60')).toBeNull();
    expect(normalizeTime('0800')).toBeNull();
    expect(normalizeTime('')).toBeNull();
    expect(normalizeTime(null)).toBeNull();
  });

  it('checks the start and end times: an equal end passes, an earlier one does not', () => {
    expect(timeErrors('08:00', '17:00')).toEqual({ start: null, end: null });
    expect(timeErrors('09:00', '9:00')).toEqual({ start: null, end: null });
    expect(timeErrors('17:00', '08:00')).toEqual({ start: null, end: END_TIME_BEFORE_START_MESSAGE });
    expect(timeErrors('25:00', '')).toEqual({ start: START_TIME_INVALID_MESSAGE, end: END_TIME_INVALID_MESSAGE });
  });

  it('finds overlapping periods with the end dates included', () => {
    expect(overlaps('2026-01-01', '2026-01-31', '2026-01-31T00:00:00', '2026-02-28')).toBeTrue();
    expect(overlaps('2026-01-01', '2026-01-31', '2026-02-01', '2026-02-28')).toBeFalse();
    expect(overlaps('2026-01-20', '2026-01-10', '2026-01-01', '2026-01-31')).toBeFalse();
    expect(overlaps('2026-01-01', null, '2030-01-01', '2030-01-02')).toBeTrue();
  });

  it('locks old rows and part of the current template like the legacy grid', () => {
    expect(editableOf('2026-03-09', '2026-03-11', TODAY)).toBe('Limited');
    expect(editableOf('2026-03-10', '2026-12-31', TODAY)).toBe('All');
    expect(editableOf('2026-01-01', '2026-03-10', TODAY)).toBe('All');
    expect(editableOf('2026-01-01', '2026-03-09', TODAY)).toBe('None');
    expect(editableOf('2027-01-01', '2027-06-30', TODAY)).toBe('All');
  });

  it('shows the current template rows: those that end today or later', () => {
    expect(isCurrentOrFuture(row('2026-01-01', '2026-03-10T00:00:00'), TODAY)).toBeTrue();
    expect(isCurrentOrFuture(row('2026-01-01', '2026-03-09T00:00:00'), TODAY)).toBeFalse();
    expect(isCurrentOrFuture(row('2026-01-01', null), TODAY)).toBeTrue();
  });

  it('knows when a template is valid today (the note of Add Template)', () => {
    expect(hasCurrentTemplate([row('2026-01-01', '2026-12-31')], TODAY)).toBeTrue();
    expect(hasCurrentTemplate([row('2026-03-10', '2026-12-31'), row('2025-01-01', '2025-12-31')], TODAY)).toBeFalse();
  });

  it('checks an hours or cost value against 0 and its limit', () => {
    expect(amountError(null, 'Cost OT', 9999.99)).toBe('Cost OT is required.');
    expect(amountError(-0.5, 'Travel To Hrs', 24)).toBe('Travel To Hrs should be greater or equal to 0');
    expect(amountError(24.5, 'Travel Max Hrs', 24)).toBe('Travel Max Hrs should be 24 or less.');
    expect(amountError(0, 'Cost Km', 9999.99)).toBeNull();
    expect(amountError(24, 'Travel Max Hrs', 24)).toBeNull();
  });

  it('formats dates and amounts like the legacy columns', () => {
    expect(toApiDate('2026-05-01')).toBe('2026-05-01T00:00:00');
    expect(toApiDate('2026-05-01T00:00:00')).toBe('2026-05-01T00:00:00');
    expect(toApiDate('')).toBeNull();
    expect(amountText(1.5)).toBe('1.50');
    expect(amountText(null)).toBe('');
    expect(dateLimitError('2080-01-01')).toBe('Enter a date between 01/01/1900 and 06/06/2079.');
    expect(dateLimitError('2026-01-01')).toBeNull();
  });
});
