import { toIsoDate } from '../../shared/utils/format';
import { SetupRecord, SetupTableSchema } from './setup.models';

/** Encodes an API route ("automated-reports/code-off") segment by segment, keeping the slashes. */
export function encodeRoute(route: string): string {
  return route
    .split('/')
    .filter((segment) => segment.length > 0)
    .map((segment) => encodeURIComponent(segment))
    .join('/');
}

/** One URL segment for a key value: dates as yyyy-MM-dd, numbers as plain digits, text URL-encoded. */
export function encodeKeyValue(value: unknown, type: string | undefined): string {
  if (value === null || value === undefined || value === '') {
    throw new Error('A key value is missing.');
  }
  if (type === 'date' || type === 'dateTime') {
    const iso = toIsoDate(String(value));
    if (!iso) throw new Error(`"${String(value)}" is not a date.`);
    return iso;
  }
  return encodeURIComponent(String(value).trim());
}

/** The key values of a record, in key order. */
export function keyValuesOf(schema: SetupTableSchema, record: SetupRecord): unknown[] {
  return schema.keys.map((key) => record[key]);
}

/** "{key1}/{key2}/..." for the GET/PUT/DELETE endpoints of one record. */
export function keyPath(schema: SetupTableSchema, values: unknown[]): string {
  if (values.length !== schema.keys.length) {
    throw new Error(`Expected ${schema.keys.length} key values.`);
  }
  return schema.keys
    .map((key, index) => encodeKeyValue(values[index], schema.fields.find((field) => field.name === key)?.type))
    .join('/');
}

/** A stable identity for a row (used to track rows in lists). */
export function recordKey(schema: SetupTableSchema, record: SetupRecord): string {
  return schema.keys.map((key) => String(record[key] ?? '')).join('|');
}
