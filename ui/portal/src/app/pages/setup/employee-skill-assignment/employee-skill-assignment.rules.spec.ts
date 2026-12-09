import { assignmentKey, dateLimitError, dateRangeError, proficiencyText, toApiDate } from './employee-skill-assignment.rules';

describe('employee skill assignment rules', () => {
  it('converts a date input to the API value and blank to null', () => {
    expect(toApiDate('2026-05-01')).toBe('2026-05-01T00:00:00');
    expect(toApiDate('2026-05-01T00:00:00')).toBe('2026-05-01T00:00:00');
    expect(toApiDate('  ')).toBeNull();
    expect(toApiDate(null)).toBeNull();
  });

  it('accepts equal dates and rejects an end before the start', () => {
    expect(dateRangeError('2026-05-01', '2026-05-01')).toBeNull();
    expect(dateRangeError('2026-05-01T00:00:00', '2026-05-02T00:00:00')).toBeNull();
    expect(dateRangeError('2026-05-02', '2026-05-01')).toBe('End Date should be greater than Start Date.');
    expect(dateRangeError('2026-05-02', null)).toBeNull();
    expect(dateRangeError(null, '2026-05-01')).toBeNull();
  });

  it('keeps dates inside the smalldatetime range', () => {
    expect(dateLimitError('1900-01-01')).toBeNull();
    expect(dateLimitError('2079-06-06T00:00:00')).toBeNull();
    expect(dateLimitError('1899-12-31')).not.toBeNull();
    expect(dateLimitError('2079-06-07')).not.toBeNull();
    expect(dateLimitError(null)).toBeNull();
  });

  it('shows proficiency with one decimal and builds selection keys without the padding of the code', () => {
    expect(proficiencyText(1)).toBe('1.0');
    expect(proficiencyText(2.5)).toBe('2.5');
    expect(proficiencyText(null)).toBe('');
    expect(assignmentKey(7, 'FB ')).toBe('7|FB');
  });
});
