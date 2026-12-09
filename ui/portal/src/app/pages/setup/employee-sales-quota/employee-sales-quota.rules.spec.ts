import {
  addMonths,
  defaultQuotaEffectiveDate,
  digitsMessage,
  fitsDigits,
  formatCurrency,
  formatLegacyDate,
  formatTwoDecimals,
  inDateRange,
  isFirstOfMonth,
  keyOf,
  monthStart,
  parseAmount,
  percentageChanged,
  quotaChanged,
} from './employee-sales-quota.rules';

describe('employee sales quota rules', () => {
  it('defaults a new quota row to the current month, then to the month after the latest row (legacy btnAd_Click)', () => {
    expect(defaultQuotaEffectiveDate([], '2026-12-01T00:00:00')).toBe('2026-12-01T00:00:00');
    expect(defaultQuotaEffectiveDate(['2016-01-01T00:00:00'], '2026-12-01T00:00:00')).toBe('2026-12-01T00:00:00');
    expect(defaultQuotaEffectiveDate(['2016-01-01T00:00:00', '2026-12-01T00:00:00'], '2026-12-01T00:00:00')).toBe('2027-01-01T00:00:00');
    expect(defaultQuotaEffectiveDate(['2027-03-01T00:00:00', '2026-12-01T00:00:00'], '2026-12-01T00:00:00')).toBe('2027-04-01T00:00:00');
  });

  it('works with the first day of a month', () => {
    expect(monthStart('2026-12-15T08:30:00')).toBe('2026-12-01T00:00:00');
    expect(addMonths('2026-12-01T00:00:00', 1)).toBe('2027-01-01T00:00:00');
    expect(isFirstOfMonth('2026-12-01T00:00:00')).toBeTrue();
    expect(isFirstOfMonth('2026-12-02T00:00:00')).toBeFalse();
    expect(isFirstOfMonth(null)).toBeFalse();
  });

  it('accepts dates of the smalldatetime range only (legacy 1037)', () => {
    expect(inDateRange('1900-01-01T00:00:00')).toBeTrue();
    expect(inDateRange('2079-06-06T00:00:00')).toBeTrue();
    expect(inDateRange('1899-12-31T00:00:00')).toBeFalse();
    expect(inDateRange('2079-06-07T00:00:00')).toBeFalse();
    expect(inDateRange('')).toBeFalse();
  });

  it('checks the digits of the decimal columns (legacy 1030 to 1033)', () => {
    expect(fitsDigits('99999999999.99', 11)).toBeTrue();
    expect(fitsDigits('$1,000,000.50', 11)).toBeTrue();
    expect(fitsDigits('-5', 11)).toBeTrue();
    expect(fitsDigits('000123.100', 8)).toBeTrue();
    expect(fitsDigits('123456789012', 11)).toBeFalse();
    expect(fitsDigits('1.234', 11)).toBeFalse();
    expect(fitsDigits('123456789', 8)).toBeFalse();
    expect(fitsDigits('abc', 11)).toBeFalse();
    expect(fitsDigits('.', 11)).toBeFalse();
    expect(digitsMessage('Quota Amount', 11)).toBe('Quota Amount must be a number with at most 11 digits before and 2 digits after the decimal point.');
  });

  it('parses amounts typed with a currency symbol and separators', () => {
    expect(parseAmount('$1,250.50')).toBe(1250.5);
    expect(parseAmount(' 400 ')).toBe(400);
    expect(parseAmount('-2.5')).toBe(-2.5);
    expect(parseAmount('12a')).toBeNull();
    expect(parseAmount('')).toBeNull();
  });

  it('formats like the legacy grids', () => {
    expect(formatLegacyDate('2026-01-01T00:00:00')).toBe('01/01/2026');
    expect(formatLegacyDate(null)).toBe('');
    expect(formatCurrency(1000000)).toBe('$1,000,000.00');
    expect(formatTwoDecimals(50)).toBe('50.00');
    expect(formatTwoDecimals(50.01)).toBe('50.01');
  });

  it('tells new and changed rows from the rows as read', () => {
    const savedQuota = { effectiveDate: '2026-01-01T00:00:00', quotaAmount: 10, lastUpdateUserId: 1, lastUpdateDate: '', rowVersion: 'AA==' };
    expect(quotaChanged({ key: 'a', effectiveDate: '2026-01-01T00:00:00', quotaAmount: 10, saved: savedQuota })).toBeFalse();
    expect(quotaChanged({ key: 'a', effectiveDate: '2026-02-01T00:00:00', quotaAmount: 10, saved: savedQuota })).toBeTrue();
    expect(quotaChanged({ key: 'a', effectiveDate: '2026-01-01T00:00:00', quotaAmount: 11, saved: savedQuota })).toBeTrue();
    expect(quotaChanged({ key: 'a', effectiveDate: '2026-01-01T00:00:00', quotaAmount: 10, saved: null })).toBeTrue();

    const savedPercentage = { minimumPercentage: 0, maximumPercentage: 50, dollarsPerPercentagePoint: 400, effectiveDate: '2026-01-01T00:00:00', lastUpdateUserId: 1, lastUpdateDate: '', rowVersion: 'AA==' };
    const row = { key: 'b', minimumPercentage: 0, maximumPercentage: 50, dollarsPerPercentagePoint: 400, effectiveDate: '2026-01-01T00:00:00', saved: savedPercentage };
    expect(percentageChanged(row)).toBeFalse();
    expect(percentageChanged({ ...row, dollarsPerPercentagePoint: 450 })).toBeTrue();
    expect(percentageChanged({ ...row, effectiveDate: '2026-02-01T00:00:00' })).toBeTrue();
    expect(keyOf({ minimumPercentage: 50.0, maximumPercentage: 100, dollarsPerPercentagePoint: 1000 })).toBe('50|100|1000');
  });
});
