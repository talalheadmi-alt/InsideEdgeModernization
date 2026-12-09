import { ExportColumn, ExportRow, ExportTable, buildExportTable, downloadBlob, exportFileName, generatedLabel } from './export-file';

/** Acuative brand colours (hex without #), taken from the logo. */
export const BRAND = { navy: '1B3A6B', navyDark: '12294D', gold: 'EDB93F', stripe: 'F4F6FA', line: 'DCE1EA', text: '344054', muted: '667085' } as const;

const LOGO_FILES = ['/images/logo/acuative-logo.webp', '/images/logo/acuative-logo-dark.webp'];

export interface LogoImage {
  /** PNG data URL (PDF and Excel cannot embed WebP). */
  dataUrl: string;
  width: number;
  height: number;
}

interface LoadedLogo extends LogoImage {
  /** Mean brightness 0..255 of the lettering (the gold sun is ignored). */
  brightness: number;
}

function loadImage(src: string): Promise<HTMLImageElement> {
  return new Promise((resolve, reject) => {
    const image = new Image();
    image.onload = () => resolve(image);
    image.onerror = () => reject(new Error(`Could not load ${src}`));
    image.src = src;
  });
}

async function loadLogoFile(src: string): Promise<LoadedLogo> {
  const image = await loadImage(src);
  const canvas = document.createElement('canvas');
  canvas.width = image.naturalWidth;
  canvas.height = image.naturalHeight;
  const context = canvas.getContext('2d');
  if (!context) throw new Error('Canvas is not available');
  context.drawImage(image, 0, 0);
  const { data } = context.getImageData(0, 0, canvas.width, canvas.height);
  let sum = 0;
  let count = 0;
  for (let i = 0; i < data.length; i += 4) {
    const [r, g, b, a] = [data[i], data[i + 1], data[i + 2], data[i + 3]];
    if (a < 200) continue;
    if (r > 200 && g > 140 && b < 130) continue; // gold sun
    sum += 0.299 * r + 0.587 * g + 0.114 * b;
    count++;
  }
  return { dataUrl: canvas.toDataURL('image/png'), width: canvas.width, height: canvas.height, brightness: count ? sum / count : 0 };
}

let logos: Promise<LoadedLogo[]> | null = null;

/**
 * The Acuative logo for a light or dark background. The app ships two files; which one has light lettering is
 * measured instead of assumed. Returns null when the logo cannot be loaded, so the export still works.
 */
export async function loadLogo(background: 'light' | 'dark'): Promise<LogoImage | null> {
  try {
    logos ??= Promise.all(LOGO_FILES.map(loadLogoFile));
    const loaded = await logos;
    const sorted = [...loaded].sort((a, b) => a.brightness - b.brightness);
    return background === 'light' ? sorted[0] : sorted[sorted.length - 1];
  } catch {
    logos = null;
    return null;
  }
}

/** Keeps characters the standard PDF font can show (Latin-1). */
export function pdfSafe(text: string): string {
  return text
    .replace(/[\u2018\u2019]/g, "'")
    .replace(/[\u201C\u201D]/g, '"')
    .replace(/[\u2013\u2014]/g, '-')
    .replace(/\u2026/g, '...')
    .replace(/[\r\n\t]+/g, ' ')
    .replace(/[^\x20-\x7E\xA0-\xFF]/g, '?');
}

const rgb = (hex: string): [number, number, number] => [parseInt(hex.slice(0, 2), 16), parseInt(hex.slice(2, 4), 16), parseInt(hex.slice(4, 6), 16)];

function recordsLabel(count: number): string {
  return `${count} record${count === 1 ? '' : 's'}`;
}

export async function buildPdfDocument(table: ExportTable): Promise<Blob> {
  const [{ jsPDF }, autoTableModule, logo] = await Promise.all([import('jspdf'), import('jspdf-autotable'), loadLogo('dark')]);
  const autoTable = autoTableModule.default;

  const doc = new jsPDF({ orientation: 'landscape', unit: 'pt', format: 'a4' });
  const pageWidth = doc.internal.pageSize.getWidth();
  const pageHeight = doc.internal.pageSize.getHeight();
  const margin = 32;
  const band = 78;
  doc.setProperties({ title: pdfSafe(table.title), author: 'Acuative InsideEdge', creator: 'Acuative InsideEdge' });

  const drawBand = (): void => {
    doc.setFillColor(...rgb(BRAND.navy));
    doc.rect(0, 0, pageWidth, band, 'F');
    doc.setFillColor(...rgb(BRAND.gold));
    doc.rect(0, band, pageWidth, 4, 'F');

    let titleX = margin;
    if (logo) {
      const height = 40;
      const width = (logo.width / logo.height) * height;
      doc.addImage(logo.dataUrl, 'PNG', margin, (band - height) / 2, width, height);
      titleX = pageWidth - margin;
    }
    // Title on the right, aligned to the page edge
    doc.setTextColor(255, 255, 255);
    doc.setFont('helvetica', 'bold');
    doc.setFontSize(19);
    const align = logo ? 'right' : 'left';
    doc.text(pdfSafe(table.title), titleX, 38, { align, maxWidth: pageWidth - margin * 2 - (logo ? 200 : 0) });
    doc.setFont('helvetica', 'normal');
    doc.setFontSize(9);
    doc.setTextColor(...rgb('C9D4EA'));
    doc.text(`${generatedLabel(table.generatedAt)}  |  ${recordsLabel(table.rows.length)}`, titleX, 56, { align });
  };

  autoTable(doc, {
    head: [table.headers.map(pdfSafe)],
    body: table.rows.length ? table.rows.map((row) => row.map((cell) => pdfSafe(cell.text))) : [[{ content: 'No records.', colSpan: Math.max(table.headers.length, 1), styles: { halign: 'center' } }]],
    startY: band + 24,
    margin: { top: 36, left: margin, right: margin, bottom: 40 },
    tableWidth: pageWidth - margin * 2,
    theme: 'plain',
    styles: { font: 'helvetica', fontSize: 8, cellPadding: { top: 5.5, bottom: 5.5, left: 7, right: 7 }, textColor: rgb(BRAND.text), lineColor: rgb(BRAND.line), lineWidth: { bottom: 0.5 }, overflow: 'linebreak' },
    headStyles: { fillColor: rgb(BRAND.navy), textColor: [255, 255, 255], fontStyle: 'bold', fontSize: 8, lineWidth: { bottom: 2 }, lineColor: rgb(BRAND.gold) },
    alternateRowStyles: { fillColor: rgb(BRAND.stripe) },
    columnStyles: Object.fromEntries(table.kinds.map((kind, index) => [index, { halign: kind === 'number' ? 'right' : 'left' }]).filter(([, style]) => (style as { halign: string }).halign === 'right')),
    showHead: 'everyPage',
    didParseCell: (data) => {
      if (data.section === 'head' && table.kinds[data.column.index] === 'number') data.cell.styles.halign = 'right';
    },
    willDrawPage: (data) => {
      if (data.pageNumber === 1) drawBand();
    },
  });

  const pages = doc.getNumberOfPages();
  for (let page = 1; page <= pages; page++) {
    doc.setPage(page);
    doc.setDrawColor(...rgb(BRAND.line));
    doc.setLineWidth(0.5);
    doc.line(margin, pageHeight - 28, pageWidth - margin, pageHeight - 28);
    doc.setFont('helvetica', 'normal');
    doc.setFontSize(8);
    doc.setTextColor(...rgb(BRAND.muted));
    doc.text('Acuative  |  InsideEdge', margin, pageHeight - 15);
    doc.text(`Page ${page} of ${pages}`, pageWidth - margin, pageHeight - 15, { align: 'right' });
  }

  return doc.output('blob');
}

export async function buildXlsxDocument(table: ExportTable): Promise<Blob> {
  const [excel, logo] = await Promise.all([import('exceljs'), loadLogo('dark')]);
  const ExcelJS = (excel as unknown as { default?: typeof excel }).default ?? excel;

  const workbook = new ExcelJS.Workbook();
  workbook.creator = 'Acuative InsideEdge';
  workbook.created = table.generatedAt;
  const sheetName = (table.title.replace(/[\\/?*[\]:]/g, ' ').trim() || 'Export').slice(0, 31);
  const columnCount = Math.max(table.headers.length, 4);
  const sheet = workbook.addWorksheet(sheetName, {
    views: [{ showGridLines: false, state: 'frozen', ySplit: 6 }],
    pageSetup: { orientation: 'landscape', fitToPage: true, fitToWidth: 1, fitToHeight: 0 },
  });

  sheet.columns = Array.from({ length: columnCount }, (_, index) => {
    let longest = (table.headers[index]?.length ?? 8) + 4;
    for (const row of table.rows.slice(0, 500)) longest = Math.max(longest, row[index]?.text.length ?? 0);
    return { width: Math.min(Math.max(longest + 2, 12), 50) };
  });

  const fill = (hex: string): import('exceljs').Fill => ({ type: 'pattern', pattern: 'solid', fgColor: { argb: `FF${hex}` } });
  const paint = (rowNumber: number, hex: string): void => {
    for (let c = 1; c <= columnCount; c++) sheet.getCell(rowNumber, c).fill = fill(hex);
  };

  // Row 1: logo band
  sheet.getRow(1).height = 54;
  paint(1, BRAND.navy);
  if (logo) {
    const imageId = workbook.addImage({ base64: logo.dataUrl, extension: 'png' });
    const height = 40;
    sheet.addImage(imageId, { tl: { col: 0.15, row: 0.13 }, ext: { width: (logo.width / logo.height) * height, height } });
  }
  // Row 2: gold stripe
  sheet.getRow(2).height = 4;
  paint(2, BRAND.gold);
  // Row 3: title, row 4: subtitle
  sheet.getRow(3).height = 34;
  sheet.mergeCells(3, 1, 3, columnCount);
  const title = sheet.getCell(3, 1);
  title.value = table.title;
  title.font = { name: 'Calibri', size: 20, bold: true, color: { argb: `FF${BRAND.navy}` } };
  title.alignment = { vertical: 'middle', indent: 1 };
  sheet.mergeCells(4, 1, 4, columnCount);
  const subtitle = sheet.getCell(4, 1);
  subtitle.value = `${generatedLabel(table.generatedAt)}  ·  ${recordsLabel(table.rows.length)}`;
  subtitle.font = { name: 'Calibri', size: 10, color: { argb: `FF${BRAND.muted}` } };
  subtitle.alignment = { vertical: 'middle', indent: 1 };
  sheet.getRow(5).height = 8;

  // Row 6: header
  const headerRow = sheet.getRow(6);
  headerRow.height = 26;
  table.headers.forEach((header, index) => {
    const cell = headerRow.getCell(index + 1);
    cell.value = header;
    cell.fill = fill(BRAND.navy);
    cell.font = { name: 'Calibri', size: 10, bold: true, color: { argb: 'FFFFFFFF' } };
    cell.alignment = { vertical: 'middle', horizontal: table.kinds[index] === 'number' ? 'right' : 'left', indent: 1 };
    cell.border = { bottom: { style: 'medium', color: { argb: `FF${BRAND.gold}` } } };
  });

  table.rows.forEach((row, rowIndex) => {
    const excelRow = sheet.getRow(7 + rowIndex);
    excelRow.height = 20;
    row.forEach((value, index) => {
      const cell = excelRow.getCell(index + 1);
      cell.value = value.number !== undefined ? value.number : value.text;
      cell.font = { name: 'Calibri', size: 10, color: { argb: `FF${BRAND.text}` } };
      cell.alignment = { vertical: 'middle', horizontal: table.kinds[index] === 'number' ? 'right' : 'left', indent: 1 };
      cell.border = { bottom: { style: 'thin', color: { argb: `FF${BRAND.line}` } } };
      if (rowIndex % 2 === 1) cell.fill = fill(BRAND.stripe);
    });
  });

  if (table.headers.length) {
    sheet.autoFilter = { from: { row: 6, column: 1 }, to: { row: 6 + Math.max(table.rows.length, 1), column: table.headers.length } };
  }

  const buffer = await workbook.xlsx.writeBuffer();
  return new Blob([buffer], { type: XLSX_MIME });
}

export const XLSX_MIME = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet';
export const PDF_MIME = 'application/pdf';

export async function exportToExcel(title: string, columns: readonly ExportColumn[], rows: readonly ExportRow[]): Promise<void> {
  const table = buildExportTable(title, columns, rows);
  downloadBlob(await buildXlsxDocument(table), `${exportFileName(title, table.generatedAt)}.xlsx`, XLSX_MIME);
}

export async function exportToPdf(title: string, columns: readonly ExportColumn[], rows: readonly ExportRow[]): Promise<void> {
  const table = buildExportTable(title, columns, rows);
  downloadBlob(await buildPdfDocument(table), `${exportFileName(title, table.generatedAt)}.pdf`, PDF_MIME);
}
