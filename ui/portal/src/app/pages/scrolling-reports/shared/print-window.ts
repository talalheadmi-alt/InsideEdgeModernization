/** Text made safe for the HTML of a print window. */
export function escapeHtml(value: unknown): string {
  return String(value ?? '')
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#39;');
}

/** Line breaks of a legacy multi-line field ("SN:___\n") as HTML. */
export function lines(value: unknown): string {
  return escapeHtml(value).replace(/\r?\n/g, '<br />');
}

/** A table of a printed report: the headings and one cell per column of each row (already HTML). */
export function htmlTable(headings: string[], rows: string[][]): string {
  const head = headings.map((h) => `<th>${escapeHtml(h)}</th>`).join('');
  const body = rows.map((row) => `<tr>${row.map((cell) => `<td>${cell}</td>`).join('')}</tr>`).join('');
  return `<table><thead><tr>${head}</tr></thead><tbody>${body}</tbody></table>`;
}

/** Black on white, as the legacy printed reports; one ".page" per sheet. */
const PRINT_STYLES = `
  body { font-family: Arial, Helvetica, sans-serif; font-size: 9pt; color: black; background: white; margin: 16px; }
  h1 { font-size: 13pt; margin: 0 0 8px; }
  h2 { font-size: 10pt; margin: 12px 0 4px; }
  table { width: 100%; border-collapse: collapse; margin-top: 6px; }
  th, td { border: 1px solid black; padding: 2px 4px; text-align: start; vertical-align: top; }
  th { font-weight: bold; }
  .page { page-break-after: always; }
  .page:last-child { page-break-after: auto; }
  .grid { display: grid; grid-template-columns: 1fr 1fr; gap: 4px 16px; }
  .note { font-weight: bold; margin: 6px 0; }
  .strong { font-weight: bold; }
  .muted { margin-top: 8px; }
`;

/**
 * Opens a print window with the report and the browser's print dialog (the legacy screens printed their RDLC reports
 * directly). False when the browser blocked the window.
 */
export function openPrintWindow(title: string, bodyHtml: string): boolean {
  const view = window.open('', '_blank');
  if (!view) return false;
  view.document.open();
  view.document.write(
    `<!DOCTYPE html><html><head><meta charset="utf-8" /><title>${escapeHtml(title)}</title><style>${PRINT_STYLES}</style></head>` +
      `<body>${bodyHtml}</body></html>`,
  );
  view.document.close();
  view.focus();
  view.print();
  return true;
}

/** Shown when the browser blocks the print window. */
export const PRINT_BLOCKED_MESSAGE = 'The report could not be opened. Allow pop-ups for this site and print again.';
