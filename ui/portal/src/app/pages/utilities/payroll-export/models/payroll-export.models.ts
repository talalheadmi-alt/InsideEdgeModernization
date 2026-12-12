/** Legacy menu_name of Utilities > Payroll Export. */
export const PAYROLL_EXPORT_MENU = 'PayrollExport';

export interface PayrollPeriod {
  payDate: string;
  startDate: string;
  endDate: string;
  payrollNumber: number;
  w2Year: number;
  closedIndicator: string | null;
}

export interface PayrollRow {
  zone: number | null;
  employeeId: number;
  employeeName: string;
  payrollNumber: string | null;
  straightTimeHours: number;
  travelHours: number;
  overtimeHours: number;
  doubleTimeHours: number;
  idleHours: number;
  calloutHours: number;
  onCallHours: number;
  holidayHours: number;
  paidTimeOffHours: number;
  bereavementHours: number;
  juryDutyHours: number;
  carAllowanceAmount: number;
  overnightAmount: number;
  expensesApprovedAmount: number;
}

export interface PayrollExportData {
  locked: PayrollRow[];
  notLocked: PayrollRow[];
}

export interface PayrollFile {
  fileName: string;
  content: Blob;
}

/** The amount columns the legacy SetTotals sums into the TOTALS row. */
export const PAYROLL_AMOUNT_KEYS = [
  'straightTimeHours',
  'travelHours',
  'overtimeHours',
  'doubleTimeHours',
  'idleHours',
  'calloutHours',
  'onCallHours',
  'holidayHours',
  'paidTimeOffHours',
  'bereavementHours',
  'juryDutyHours',
  'carAllowanceAmount',
  'overnightAmount',
  'expensesApprovedAmount',
] as const satisfies readonly (keyof PayrollRow)[];
