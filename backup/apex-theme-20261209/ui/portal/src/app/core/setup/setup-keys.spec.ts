import { makeField, makeSchema } from '../../testing/setup-testing';
import { encodeKeyValue, encodeRoute, keyPath, keyValuesOf, recordKey } from './setup-keys';

describe('setup keys', () => {
  it('encodes routes segment by segment and keeps the slashes', () => {
    expect(encodeRoute('automated-reports/code-off')).toBe('automated-reports/code-off');
    expect(encodeRoute('/a b/c?d/')).toBe('a%20b/c%3Fd');
  });

  it('encodes key values for URLs', () => {
    expect(encodeKeyValue(' US ', 'string')).toBe('US');
    expect(encodeKeyValue('A/B', 'string')).toBe('A%2FB');
    expect(encodeKeyValue(42, 'integer')).toBe('42');
    expect(encodeKeyValue('2024-12-25T00:00:00', 'date')).toBe('2024-12-25');
    expect(() => encodeKeyValue('', 'string')).toThrowError(/missing/);
    expect(() => encodeKeyValue(null, 'string')).toThrowError(/missing/);
    expect(() => encodeKeyValue('soon', 'date')).toThrowError(/not a date/);
  });

  it('builds the key path in key order', () => {
    const schema = makeSchema({
      keys: ['regionCd', 'effectiveDt'],
      fields: [makeField({ name: 'regionCd', isKey: true }), makeField({ name: 'effectiveDt', type: 'date', isKey: true })],
    });

    expect(keyPath(schema, ['N E', '2025-01-31T00:00:00'])).toBe('N%20E/2025-01-31');
    expect(() => keyPath(schema, ['NE'])).toThrowError(/Expected 2 key values/);
    expect(keyValuesOf(schema, { regionCd: 'NE', effectiveDt: '2025-01-31T00:00:00' })).toEqual(['NE', '2025-01-31T00:00:00']);
    expect(recordKey(schema, { regionCd: 'NE', effectiveDt: null })).toBe('NE|');
  });
});
