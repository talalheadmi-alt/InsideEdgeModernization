import { LaborRateDto } from './labor-codes.models';
import {
  CarryOptions,
  DAY_RANGE_MESSAGE,
  DEFAULT_CARRY_OPTIONS,
  HOLIDAY,
  MONDAY,
  OVERNIGHT_RANGE_MESSAGE,
  RATE_DIGITS_MESSAGE,
  RATE_FORMAT_MESSAGE,
  SATURDAY,
  SUNDAY,
  applyCellValue,
  buildGrid,
  buildSaveCells,
  carryRows,
  carryTargets,
  changedHours,
  dayRangeError,
  discardChanges,
  formatRatePart,
  overnightRangeError,
  parseRateInput,
} from './labor-rates.rules';

function rate(dayId: number, hourId: number, straightTimeRate = 250, minimumBillingHours = 3): LaborRateDto {
  return { dayId, hourId, straightTimeRate, minimumBillingHours, lastUpdateUserId: 1, lastUpdateDt: '2024-01-01T00:00:00', rowVersion: `v${dayId}-${hourId}` };
}

function fullGrid(): LaborRateDto[] {
  const rates: LaborRateDto[] = [];
  for (let hour = 1; hour <= 24; hour++) for (let day = 1; day <= 8; day++) rates.push(rate(day, hour));
  return rates;
}

const NO_CARRY: CarryOptions = { ...DEFAULT_CARRY_OPTIONS, mondayToWeekdays: false, sundayToSaturday: false, sundayToHoliday: false };

describe('labor rate rules', () => {
  it('maps the legacy default ranges to the grid rows (8 AM to 5 PM, 5 PM to 8 AM)', () => {
    expect(carryRows(DEFAULT_CARRY_OPTIONS)).toEqual({ fromDay: 8, toDay: 16, fromNight: 17, toNight: 7 });
    expect(carryRows({ ...DEFAULT_CARRY_OPTIONS, dayFrom: { hour: 12, meridiem: 'AM' }, dayTo: { hour: 12, meridiem: 'AM' } })).toEqual(
      jasmine.objectContaining({ fromDay: 0, toDay: 23 }),
    );
  });

  it('uses Sunday for Saturday and Holiday', () => {
    expect(carryTargets(3, SUNDAY, DEFAULT_CARRY_OPTIONS)).toEqual([
      [3, SATURDAY],
      [3, HOLIDAY],
    ]);
    expect(carryTargets(3, SUNDAY, { ...DEFAULT_CARRY_OPTIONS, sundayToHoliday: false })).toEqual([[3, SATURDAY]]);
    expect(carryTargets(3, SATURDAY, DEFAULT_CARRY_OPTIONS)).toEqual([]);
  });

  it('carries Monday to the weekdays of the same hour', () => {
    expect(carryTargets(3, MONDAY, DEFAULT_CARRY_OPTIONS)).toEqual([
      [3, 2],
      [3, 3],
      [3, 4],
      [3, 5],
    ]);
    expect(carryTargets(3, MONDAY, NO_CARRY)).toEqual([]);
  });

  it('carries the first hour of the same-day range to the whole range and weekdays', () => {
    const targets = carryTargets(8, MONDAY, DEFAULT_CARRY_OPTIONS);
    expect(targets.length).toBe(9 * 5 - 1);
    expect(targets).toContain([16, 5]);
    expect(targets).not.toContain([17, 1]);
  });

  it('carries the first overnight hour across midnight', () => {
    const rows = new Set(carryTargets(17, MONDAY, DEFAULT_CARRY_OPTIONS).map(([row]) => row));
    expect([...rows].sort((a, b) => a - b)).toEqual([0, 1, 2, 3, 4, 5, 6, 7, 17, 18, 19, 20, 21, 22, 23]);
  });

  it('reports the legacy range messages and ignores an empty overnight range', () => {
    const badDay: CarryOptions = { ...DEFAULT_CARRY_OPTIONS, dayFrom: { hour: 5, meridiem: 'PM' }, dayTo: { hour: 3, meridiem: 'PM' } };
    const sameNight: CarryOptions = { ...DEFAULT_CARRY_OPTIONS, overnightFrom: { hour: 5, meridiem: 'PM' }, overnightTo: { hour: 5, meridiem: 'PM' } };
    expect(dayRangeError(DEFAULT_CARRY_OPTIONS)).toBeNull();
    expect(dayRangeError(badDay)).toBe(DAY_RANGE_MESSAGE);
    expect(overnightRangeError(DEFAULT_CARRY_OPTIONS)).toBeNull();
    expect(overnightRangeError(sameNight)).toBe(OVERNIGHT_RANGE_MESSAGE);
    expect(carryTargets(17, MONDAY, sameNight).length).toBe(4);
  });

  it('parses the legacy cell input', () => {
    expect(parseRateInput('$1,25.5')).toEqual({ value: 125.5 });
    expect(parseRateInput(' 95 ')).toEqual({ value: 95 });
    expect(parseRateInput('0')).toEqual({ error: RATE_FORMAT_MESSAGE });
    expect(parseRateInput('')).toEqual({ error: RATE_FORMAT_MESSAGE });
    expect(parseRateInput('abc')).toEqual({ error: RATE_FORMAT_MESSAGE });
    expect(parseRateInput('-5')).toEqual({ error: RATE_FORMAT_MESSAGE });
    expect(parseRateInput('1000')).toEqual({ error: RATE_DIGITS_MESSAGE });
    expect(parseRateInput('1.255')).toEqual({ error: RATE_DIGITS_MESSAGE });
    expect(parseRateInput('1.250')).toEqual({ value: 1.25 });
  });

  it('builds the 24 by 8 grid and finds the changed hours', () => {
    const grid = buildGrid([rate(1, 1, 250, 3), rate(8, 24, 335, 4)]);
    expect(grid.length).toBe(24);
    expect(grid[0].length).toBe(8);
    expect(grid[0][0]).toEqual({ rate: 250, hours: 3, rowVersion: 'v1-1', savedRate: 250, savedHours: 3 });
    expect(grid[23][7].rate).toBe(335);
    expect(grid[5][3].rate).toBeNull();
    expect(changedHours(grid)).toEqual([]);

    const changed = applyCellValue(grid, 0, SUNDAY, 'rate', 99, DEFAULT_CARRY_OPTIONS);
    expect(grid[0][0].rate).toBe(250);
    expect([changed[0][0].rate, changed[0][SATURDAY].rate, changed[0][HOLIDAY].rate]).toEqual([99, 99, 99]);
    expect(changedHours(changed)).toEqual([0]);
    expect(changedHours(discardChanges(changed))).toEqual([]);
  });

  it('saves every day of each changed hour with the timestamps that were read', () => {
    const grid = applyCellValue(buildGrid(fullGrid()), 9, MONDAY, 'hours', 2.5, NO_CARRY);

    const result = buildSaveCells(grid);

    expect('cells' in result).toBeTrue();
    const cells = 'cells' in result ? result.cells : [];
    expect(cells.length).toBe(8);
    expect(cells.every((cell) => cell.hourId === 10)).toBeTrue();
    expect(cells.find((cell) => cell.dayId === 2)).toEqual({ dayId: 2, hourId: 10, straightTimeRate: 250, minimumBillingHours: 2.5, rowVersion: 'v2-10' });
    expect(cells.find((cell) => cell.dayId === 1)?.minimumBillingHours).toBe(3);
  });

  it('needs both values of a new cell and leaves empty cells of the row out', () => {
    const partial = applyCellValue(buildGrid([rate(1, 1)]), 0, 3, 'rate', 80, NO_CARRY);
    expect(buildSaveCells(partial)).toEqual({ error: 'Enter both Rate/Min and Hrs for Wednesday 12-1AM.' });

    const complete = applyCellValue(partial, 0, 3, 'hours', 2, NO_CARRY);
    const result = buildSaveCells(complete);
    expect('cells' in result ? result.cells.map((cell) => [cell.dayId, cell.rowVersion]) : []).toEqual([
      [1, 'v1-1'],
      [4, null],
    ]);
  });

  it('formats a rate as currency and hours with two decimals', () => {
    expect(formatRatePart(250, 'rate')).toBe('$250.00');
    expect(formatRatePart(3, 'hours')).toBe('3.00');
    expect(formatRatePart(null, 'rate')).toBe('');
  });
});
