import { formatDate, formatDateTime, formatDecimal } from '../../../utils/format';

/** Column shape the export needs. `DataTableColumn` fits it. */
export interface ExportColumn {
  key: string;
  label: string;
  kind?: 'text' | 'integer' | 'decimal' | 'flag' | 'boolean' | 'date' | 'dateTime';
  scale?: number | null;
}

export type ExportRow = Record<string, unknown>;

export interface ExportCell {
  /** Text as the table shows it. */
  text: string;
  /** Set for integer and decimal columns so Excel stores a number. */
  number?: number;
}

export interface ExportTable {
  title: string;
  generatedAt: Date;
  headers: string[];
  kinds: ('text' | 'number')[];
  rows: ExportCell[][];
}

/** Display text of one cell, the same text the data table shows ("Y" and "N" read Yes and No). */
export function exportCell(value: unknown, column: ExportColumn): ExportCell {
  if (value === null || value === undefined || value === '') return { text: '' };
  switch (column.kind) {
    case 'flag':
    case 'boolean': {
      if (value === true || value === 'Y' || value === 'y') return { text: 'Yes' };
      if (value === false || value === 'N' || value === 'n') return { text: 'No' };
      return { text: String(value) };
    }
    case 'date':
      return { text: formatDate(String(value)) };
    case 'dateTime':
      return { text: formatDateTime(String(value)) };
    case 'integer':
    case 'decimal': {
      const number = typeof value === 'number' ? value : Number(value);
      const text = column.kind === 'decimal' ? formatDecimal(value as number | string, column.scale) : String(value);
      return Number.isFinite(number) ? { text, number } : { text };
    }
    default:
      return { text: String(value) };
  }
}

export function buildExportTable(title: string, columns: readonly ExportColumn[], rows: readonly ExportRow[], generatedAt = new Date()): ExportTable {
  return {
    title,
    generatedAt,
    headers: columns.map((column) => column.label),
    kinds: columns.map((column) => (column.kind === 'integer' || column.kind === 'decimal' ? 'number' : 'text')),
    rows: rows.map((row) => columns.map((column) => exportCell(row[column.key], column))),
  };
}

/** "Warehouse Bins", 2025-01-31 -> "warehouse-bins-2025-01-31". */
export function exportFileName(title: string, date = new Date()): string {
  const slug =
    title
      .toLowerCase()
      .replace(/[^a-z0-9]+/g, '-')
      .replace(/^-+|-+$/g, '') || 'export';
  const pad = (n: number): string => String(n).padStart(2, '0');
  return `${slug}-${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

export function generatedLabel(date: Date): string {
  return `Generated ${new Intl.DateTimeFormat('en-US', { dateStyle: 'medium', timeStyle: 'short' }).format(date)}`;
}

export function downloadBlob(data: BlobPart, fileName: string, mime: string): void {
  const url = URL.createObjectURL(new Blob([data], { type: mime }));
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.style.display = 'none';
  document.body.appendChild(link);
  link.click();
  link.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

