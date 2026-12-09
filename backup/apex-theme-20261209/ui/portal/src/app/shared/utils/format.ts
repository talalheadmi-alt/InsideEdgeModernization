/** Display helpers. API dates are server local time without an offset; they are never shifted between time zones. */

const DATE_PARTS = /^(\d{4})-(\d{2})-(\d{2})(?:[T ](\d{2}):(\d{2})(?::(\d{2}))?)?/;

const dateFormatter = new Intl.DateTimeFormat('en-US', { year: 'numeric', month: 'short', day: '2-digit' });
const dateTimeFormatter = new Intl.DateTimeFormat('en-US', {
  year: 'numeric',
  month: 'short',
  day: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
});

/** Up to two initials from a name ("John Doe" -> "JD"). */
export function initialsOf(name: string | null | undefined): string {
  const words = (name ?? '').trim().split(/\s+/).filter(Boolean);
  if (!words.length) return '?';
  const letters = words.length === 1 ? words[0].slice(0, 2) : words[0][0] + words[words.length - 1][0];
  return letters.toUpperCase();
}

/** Splits "2024-12-25T08:30:00" into a local Date without any time-zone conversion. */
export function parseLocalDateTime(value: string | null | undefined): Date | null {
  if (!value) return null;
  const match = DATE_PARTS.exec(value);
  if (!match) return null;
  const [, year, month, day, hour = '0', minute = '0', second = '0'] = match;
  return new Date(Number(year), Number(month) - 1, Number(day), Number(hour), Number(minute), Number(second));
}

/** "2024-12-25T00:00:00" -> "Dec 25, 2024". */
export function formatDate(value: string | null | undefined): string {
  const date = parseLocalDateTime(value);
  return date ? dateFormatter.format(date) : '';
}

/** "2024-12-25T08:30:00" -> "Dec 25, 2024, 08:30 AM". */
export function formatDateTime(value: string | null | undefined): string {
  const date = parseLocalDateTime(value);
  return date ? dateTimeFormatter.format(date) : '';
}

/** "2024-12-25T08:30:00" -> "2024-12-25" (the form used in URLs and date inputs). */
export function toIsoDate(value: string | null | undefined): string {
  const match = value ? DATE_PARTS.exec(value) : null;
  return match ? `${match[1]}-${match[2]}-${match[3]}` : '';
}

/** Fixed decimals for decimal columns ("12.5" with scale 2 -> "12.50"). */
export function formatDecimal(value: number | string | null | undefined, scale: number | null | undefined): string {
  if (value === null || value === undefined || value === '') return '';
  const number = typeof value === 'number' ? value : Number(value);
  if (!Number.isFinite(number)) return String(value);
  return scale !== null && scale !== undefined ? number.toFixed(scale) : String(number);
}
