import { XLSX_MIME } from '../../../../shared/components/ui/export-menu/export-documents';
import { downloadBlob } from '../../../../shared/components/ui/export-menu/export-file';
import { PayrollRow } from '../models/payroll-export.models';

/** The legacy btnExport_Click columns: the grid captions with Bereavement, Car Allowance and Overnight spelled out. */
const EXCEL_COLUMNS: readonly { key: keyof PayrollRow; header: string }[] = [
  { key: 'zone', header: 'Region' },
  { key: 'employeeId', header: 'Tech ID' },
  { key: 'employeeName', header: 'Employee Name' },
  { key: 'payrollNumber', header: 'Payroll ID' },
  { key: 'straightTimeHours', header: 'ST Hrs' },
  { key: 'travelHours', header: 'Travel Hrs' },
  { key: 'overtimeHours', header: 'OT Hrs' },
  { key: 'doubleTimeHours', header: 'DT Hrs' },
  { key: 'idleHours', header: 'NCT Hrs' },
  { key: 'calloutHours', header: 'Callout Hrs' },
  { key: 'onCallHours', header: 'On Call' },
  { key: 'holidayHours', header: 'Holiday' },
  { key: 'paidTimeOffHours', header: 'PTO' },
  { key: 'bereavementHours', header: 'Bereavement' },
  { key: 'juryDutyHours', header: 'Jury Duty' },
  { key: 'carAllowanceAmount', header: 'Car Allowance' },
  { key: 'overnightAmount', header: 'Overnight' },
  { key: 'expensesApprovedAmount', header: 'Expense' },
];

/** "M-d-yyyy" of an ISO date, as the legacy ToShortDateString with the slashes replaced. */
export function legacyFileDate(isoDate: string): string {
  const [year, month, day] = isoDate.slice(0, 10).split('-').map(Number);
  return `${month}-${day}-${year}`;
}

/** Legacy "Export To Excel": {M-d-yyyy}_IE_EXPORT.xlsx with the Locked and Not Locked sheets. */
export async function exportPayrollWorkbook(payrollDate: string, locked: readonly PayrollRow[], notLocked: readonly PayrollRow[]): Promise<void> {
  const excel = await import('exceljs');
  const ExcelJS = (excel as unknown as { default?: typeof excel }).default ?? excel;
  const workbook = new ExcelJS.Workbook();
  for (const [name, rows] of [
    ['Locked', locked],
    ['Not Locked', notLocked],
  ] as const) {
    const sheet = workbook.addWorksheet(name);
    sheet.columns = EXCEL_COLUMNS.map((c) => ({ header: c.header, key: c.key, width: c.key === 'employeeName' ? 30 : 12 }));
    sheet.getRow(1).font = { bold: true };
    for (const row of rows) sheet.addRow(row);
  }
  const buffer = await workbook.xlsx.writeBuffer();
  downloadBlob(buffer, `${legacyFileDate(payrollDate)}_IE_EXPORT.xlsx`, XLSX_MIME);
}
