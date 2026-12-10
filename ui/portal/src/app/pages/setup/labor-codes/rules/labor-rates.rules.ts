import { LaborRateCellRequest, LaborRateDto } from '../models/labor-codes.models';

/**
 * Rules of the labor rate grid (legacy Client Profile\LaborRates.cs): 24 hour rows by 8 day columns (Sunday to
 * Saturday and Holiday), each with a Rate/Min (straight_time_rate) and Hrs (minimum_billing_hours) value.
 */

/** Day columns; the day id is the index + 1. */
export const LABOR_RATE_DAYS = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Holiday'] as const;

/** Hour rows of the legacy strArrHourId; the hour id is the index + 1. */
export const LABOR_RATE_HOURS = [
  '12-1AM', '1-2AM', '2-3AM', '3-4AM', '4-5AM', '5-6AM', '6-7AM', '7-8AM', '8-9AM', '9-10AM', '10-11AM', '11-12PM',
  '12-1PM', '1-2PM', '2-3PM', '3-4PM', '4-5PM', '5-6PM', '6-7PM', '7-8PM', '8-9PM', '9-10PM', '10-11PM', '11-12AM',
] as const;

export const SUNDAY = 0;
export const MONDAY = 1;
export const FRIDAY = 5;
export const SATURDAY = 6;
export const HOLIDAY = 7;

export type RatePart = 'rate' | 'hours';
export type Meridiem = 'AM' | 'PM';

/** A time of the legacy range dropdowns: 01:00 to 12:00 and AM or PM. */
export interface ClockTime {
  hour: number;
  meridiem: Meridiem;
}

/** The "Options (Auto-fill, etc)" tab of the legacy grid. */
export interface CarryOptions {
  /** "Rates made in 'Monday' Column will carry over to remaining weekdays". */
  mondayToWeekdays: boolean;
  /** "Rates made in 'Sunday' Column will be used for Saturday as well." */
  sundayToSaturday: boolean;
  /** "Rates made in 'Sunday' Column will be used for Holiday as well." */
  sundayToHoliday: boolean;
  /** "Rate for hours of day between ... and ... should have the same rate (Same Day)". */
  dayFrom: ClockTime;
  dayTo: ClockTime;
  /** "Rate for hours of day between ... and ... should have the same rate (Overnight)". */
  overnightFrom: ClockTime;
  overnightTo: ClockTime;
}

/** The legacy defaults: every carry feature checked, same day 8:00 AM to 5:00 PM, overnight 5:00 PM to 8:00 AM. */
export const DEFAULT_CARRY_OPTIONS: CarryOptions = {
  mondayToWeekdays: true,
  sundayToSaturday: true,
  sundayToHoliday: true,
  dayFrom: { hour: 8, meridiem: 'AM' },
  dayTo: { hour: 5, meridiem: 'PM' },
  overnightFrom: { hour: 5, meridiem: 'PM' },
  overnightTo: { hour: 8, meridiem: 'AM' },
};

/** Legacy message 140 (HOUR_RANGE_WITHIN_SINGLE_DAY). */
export const DAY_RANGE_MESSAGE = 'The same-day hours must start before they end, within a single day.';
/** Legacy message 141 (OVERNIGHT_HOURS_CANT_BE_EQUAL). */
export const OVERNIGHT_RANGE_MESSAGE = 'The overnight hours cannot start and end at the same time.';
/** Legacy message 142 (VALUE_NOT_IN_PROPER_FORMAT): an empty, zero or non-numeric cell is put back. */
export const RATE_FORMAT_MESSAGE = 'The value is not in the proper format. Enter a number greater than 0.';
/** Legacy message 158 (CORRECT_DECIMAL, 3 and 2). */
export const RATE_DIGITS_MESSAGE = 'Use at most 3 digits before and 2 after the decimal point.';

/** The grid rows of the same-day and overnight ranges (legacy ApplyChangesToGrid). Row n is the hour from n to n + 1. */
export function carryRows(options: CarryOptions): { fromDay: number; toDay: number; fromNight: number; toNight: number } {
  let fromDay = options.dayFrom.hour;
  let toDay = options.dayTo.hour - 1;
  let fromNight = options.overnightFrom.hour;
  let toNight = options.overnightTo.hour - 1;
  if (options.dayFrom.meridiem === 'PM' && fromDay !== 12) fromDay += 12;
  if (options.dayTo.meridiem === 'PM' && toDay !== 11) toDay += 12;
  if (options.overnightFrom.meridiem === 'PM' && fromNight !== 12) fromNight += 12;
  if (options.overnightTo.meridiem === 'PM' && toNight !== 11) toNight += 12;
  if (fromDay === 12 && options.dayFrom.meridiem === 'AM') fromDay = 0;
  if (fromNight === 12 && options.overnightFrom.meridiem === 'AM') fromNight = 0;
  if (toDay === 11 && options.dayTo.meridiem === 'AM') toDay = 23;
  if (toNight === 11 && options.overnightTo.meridiem === 'AM') toNight = 23;
  return { fromDay, toDay, fromNight, toNight };
}

/**
 * The other cells (hour index, day index) that take a value entered in a cell (legacy ApplyChangesToGrid):
 * Sunday also fills Saturday and Holiday; Monday fills Monday to Friday of the same hour, of the whole same-day
 * range when the first hour of that range is edited, or of the whole overnight range when its first hour is edited.
 */
export function carryTargets(hour: number, day: number, options: CarryOptions): [number, number][] {
  const targets: [number, number][] = [];
  if (day === SUNDAY) {
    if (options.sundayToSaturday) targets.push([hour, SATURDAY]);
    if (options.sundayToHoliday) targets.push([hour, HOLIDAY]);
    return targets;
  }
  if (day !== MONDAY || !options.mondayToWeekdays) return targets;

  const { fromDay, toDay, fromNight, toNight } = carryRows(options);
  let rows: number[];
  if (hour === fromDay && fromDay <= toDay) {
    rows = range(fromDay, toDay);
  } else if (hour === fromNight && !overnightRangeError(options)) {
    // An overnight range that starts and ends at the same time (legacy message 141) is not applied.
    rows = range(0, LABOR_RATE_HOURS.length - 1).filter((row) => row >= fromNight || row <= toNight);
  } else {
    rows = [hour];
  }
  for (const row of rows) {
    for (let weekday = MONDAY; weekday <= FRIDAY; weekday++) {
      if (row !== hour || weekday !== day) targets.push([row, weekday]);
    }
  }
  return targets;
}

/** Legacy ValidateDateTimeEntry "DAY": the start hour must be before the end hour when both are AM or both PM. */
export function dayRangeError(options: CarryOptions): string | null {
  const { dayFrom: from, dayTo: to } = options;
  return from.meridiem === to.meridiem && from.hour >= to.hour ? DAY_RANGE_MESSAGE : null;
}

/** Legacy ValidateDateTimeEntry "OVERNIGHT": the start and end cannot be the same time. */
export function overnightRangeError(options: CarryOptions): string | null {
  const { overnightFrom: from, overnightTo: to } = options;
  return from.meridiem === to.meridiem && from.hour === to.hour ? OVERNIGHT_RANGE_MESSAGE : null;
}

/** Legacy CellEndEdit: "$1,250.5" or "95" is a number; 0, blank, negative or text is refused; at most 3.2 digits. */
export function parseRateInput(text: string): { value: number } | { error: string } {
  const cleaned = (text ?? '').trim().replace(/^\$/, '').replace(/,/g, '').trim();
  if (!/^\d*(\.\d*)?$/.test(cleaned) || !/\d/.test(cleaned)) return { error: RATE_FORMAT_MESSAGE };
  const value = Number(cleaned);
  if (!Number.isFinite(value) || value === 0) return { error: RATE_FORMAT_MESSAGE };
  const [whole, fraction = ''] = cleaned.split('.');
  if (whole.replace(/^0+/, '').length > 3 || fraction.replace(/0+$/, '').length > 2) return { error: RATE_DIGITS_MESSAGE };
  return { value: Math.round(value * 100) / 100 };
}

/** One cell of the grid with the values that were read (to find the changes). */
export interface RateCell {
  rate: number | null;
  hours: number | null;
  rowVersion: string | null;
  savedRate: number | null;
  savedHours: number | null;
}

/** [hour index][day index]. */
export type RateGrid = RateCell[][];

/** The 24 by 8 grid of the rates of a contract (legacy LoadLaborRate); cells without a row are empty. */
export function buildGrid(rates: readonly LaborRateDto[]): RateGrid {
  const grid: RateGrid = LABOR_RATE_HOURS.map(() =>
    LABOR_RATE_DAYS.map(() => ({ rate: null, hours: null, rowVersion: null, savedRate: null, savedHours: null })),
  );
  for (const rate of rates) {
    const row = grid[rate.hourId - 1];
    if (!row || rate.dayId < 1 || rate.dayId > LABOR_RATE_DAYS.length) continue;
    row[rate.dayId - 1] = {
      rate: rate.straightTimeRate,
      hours: rate.minimumBillingHours,
      rowVersion: rate.rowVersion,
      savedRate: rate.straightTimeRate,
      savedHours: rate.minimumBillingHours,
    };
  }
  return grid;
}

export function isPartChanged(cell: RateCell, part: RatePart): boolean {
  return part === 'rate' ? cell.rate !== cell.savedRate : cell.hours !== cell.savedHours;
}

export function isCellChanged(cell: RateCell): boolean {
  return isPartChanged(cell, 'rate') || isPartChanged(cell, 'hours');
}

/** Hour indexes with at least one changed cell. */
export function changedHours(grid: RateGrid): number[] {
  return grid.flatMap((row, hour) => (row.some(isCellChanged) ? [hour] : []));
}

/** Sets a value and carries it to the cells of the carry features (a new grid; the cells are copied). */
export function applyCellValue(grid: RateGrid, hour: number, day: number, part: RatePart, value: number, options: CarryOptions): RateGrid {
  const next = grid.map((row) => row.map((cell) => ({ ...cell })));
  for (const [row, column] of [[hour, day] as [number, number], ...carryTargets(hour, day, options)]) {
    if (part === 'rate') next[row][column].rate = value;
    else next[row][column].hours = value;
  }
  return next;
}

/** The grid with every cell back to the values that were read. */
export function discardChanges(grid: RateGrid): RateGrid {
  return grid.map((row) => row.map((cell) => ({ ...cell, rate: cell.savedRate, hours: cell.savedHours })));
}

/**
 * Legacy Save Changes (GetFinalSaveList): every day of each changed hour row is sent with the timestamp it was read
 * with. A cell needs both values; an empty cell of the row is left out.
 */
export function buildSaveCells(grid: RateGrid): { cells: LaborRateCellRequest[] } | { error: string } {
  const cells: LaborRateCellRequest[] = [];
  for (const hour of changedHours(grid)) {
    for (let day = 0; day < LABOR_RATE_DAYS.length; day++) {
      const cell = grid[hour][day];
      if (cell.rate === null && cell.hours === null) continue;
      if (cell.rate === null || cell.hours === null) {
        return { error: `Enter both Rate/Min and Hrs for ${LABOR_RATE_DAYS[day]} ${LABOR_RATE_HOURS[hour]}.` };
      }
      cells.push({ dayId: day + 1, hourId: hour + 1, straightTimeRate: cell.rate, minimumBillingHours: cell.hours, rowVersion: cell.rowVersion });
    }
  }
  return { cells };
}

const currency = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', minimumFractionDigits: 2, maximumFractionDigits: 2 });

/** "$250.00" for a rate (legacy ToString("C")), "3.00" for hours. */
export function formatRatePart(value: number | null, part: RatePart): string {
  if (value === null || value === undefined) return '';
  return part === 'rate' ? currency.format(value) : value.toFixed(2);
}

function range(from: number, to: number): number[] {
  const rows: number[] = [];
  for (let row = from; row <= to; row++) rows.push(row);
  return rows;
}
