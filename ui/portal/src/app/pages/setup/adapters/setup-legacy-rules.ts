/**
 * Behaviour of the legacy generic maintenance grid (GenericMaintanceForm) that belongs to one screen, applied by the
 * setup record dialog while the user edits.
 */

/** Screens whose "Closed Ind" column asks message 5014 when it is ticked (GenericMaintanceForm CellContentClick). */
export const CLOSED_CONFIRM_ROUTES: ReadonlySet<string> = new Set(['billing-periods', 'payroll-schedules']);

/** Legacy message 5014 (CLOSE_IND), {0} = screen name. */
export function closeConfirmMessage(title: string): string {
  return `Do you want to close this ${title} record?`;
}

/** True for a ticked Y/N check box. */
export function isClosed(value: unknown): boolean {
  return value === true || String(value ?? '').trim().toUpperCase() === 'Y';
}

/**
 * Billing Periods: once year and month are picked, Start Date is the first day of the month and End Date the last
 * (GenericMaintanceForm, period_yr/period_mo cell change, DateTime.DaysInMonth). Null until both are valid.
 */
export function periodDates(year: unknown, month: unknown): { startDt: string; endDt: string } | null {
  const y = Number(year);
  const m = Number(month);
  if (year === null || year === '' || month === null || month === '' || !Number.isInteger(y) || !Number.isInteger(m) || m < 1 || m > 12 || y < 1) {
    return null;
  }
  const lastDay = new Date(y, m, 0).getDate();
  const pad = (n: number) => String(n).padStart(2, '0');
  const prefix = `${String(y).padStart(4, '0')}-${pad(m)}`;
  return { startDt: `${prefix}-01T00:00:00`, endDt: `${prefix}-${pad(lastDay)}T00:00:00` };
}
