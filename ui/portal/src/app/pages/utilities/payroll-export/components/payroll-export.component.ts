import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { downloadBlob } from '../../../../shared/components/ui/export-menu/export-file';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatDate } from '../../../../shared/utils/format';
import { utilityErrorText } from '../../utility-errors';
import { PAYROLL_AMOUNT_KEYS, PayrollPeriod, PayrollRow } from '../models/payroll-export.models';
import { PayrollExportApiService } from '../services/payroll-export-api.service';
import { exportPayrollWorkbook } from '../services/payroll-excel';

/** Legacy message 760 with "pay period". */
export const SELECT_PERIOD_MESSAGE = 'Please select pay period';
/** Legacy message 235. */
export const NO_DATA_MESSAGE = 'No data Found.';
/** Legacy ExportData / btnExport_Click text. */
export const NOTHING_TO_EXPORT_MESSAGE = 'There is no data to export.';

const decimal = (key: string, label: string): DataTableColumn => ({ key, label, kind: 'decimal', scale: 2 });

/** The legacy grid columns (strGridColumns). Region is the zone the procedures return. */
export const PAYROLL_COLUMNS: DataTableColumn[] = [
  { key: 'zone', label: 'Region' },
  { key: 'employeeId', label: 'Tech ID' },
  { key: 'employeeName', label: 'Employee Name' },
  { key: 'payrollNumber', label: 'Payroll ID' },
  decimal('straightTimeHours', 'ST Hrs'),
  decimal('travelHours', 'Travel Hrs'),
  decimal('overtimeHours', 'OT Hrs'),
  decimal('doubleTimeHours', 'DT Hrs'),
  decimal('idleHours', 'NCT Hrs'),
  decimal('calloutHours', 'Callout Hrs'),
  decimal('onCallHours', 'On Call'),
  decimal('holidayHours', 'Holiday'),
  decimal('paidTimeOffHours', 'PTO'),
  decimal('bereavementHours', 'Bereav'),
  decimal('juryDutyHours', 'Jury Duty'),
  decimal('carAllowanceAmount', 'Car'),
  decimal('overnightAmount', 'O/N'),
  decimal('expensesApprovedAmount', 'Expense'),
];

/** The rows with the legacy "  TOTALS" row last (none for an empty grid). */
export function withTotals(rows: readonly PayrollRow[]): Record<string, unknown>[] {
  if (!rows.length) return [];
  const totals: Record<string, unknown> = { employeeName: '  TOTALS', totals: true };
  for (const key of PAYROLL_AMOUNT_KEYS) totals[key] = rows.reduce((sum, row) => sum + (Number(row[key]) || 0), 0);
  return [...(rows as unknown as Record<string, unknown>[]), totals];
}

/**
 * Utilities > Payroll Export (legacy PayrollExport). Pick the Payroll Year and the Pay Period Ending, Retrieve the
 * locked and not locked payroll, then download the ADP file (Export Payroll File) or the workbook (Export To Excel).
 * The legacy payroll file directory does not apply: the browser saves the download.
 */
@Component({
  selector: 'app-payroll-export',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, PageBreadcrumbComponent, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './payroll-export.component.html',
})
export class PayrollExportComponent {
  private readonly api = inject(PayrollExportApiService);
  private readonly navigation = inject(NavigationService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Payroll Export';
  readonly columns = PAYROLL_COLUMNS;

  readonly years = signal<number[]>([]);
  readonly year = signal<string | undefined>(undefined);
  readonly periods = signal<PayrollPeriod[]>([]);
  readonly period = signal<string | undefined>(undefined);
  readonly locked = signal<PayrollRow[]>([]);
  readonly notLocked = signal<PayrollRow[]>([]);
  readonly retrievedFor = signal<string | null>(null);
  readonly loading = signal(false);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('utilities/payroll-export'));
  readonly yearOptions = computed(() => this.years().map((y) => ({ value: String(y), label: String(y) })));
  readonly periodOptions = computed(() =>
    this.periods().map((p) => ({
      value: p.endDate.slice(0, 10),
      label: `${formatDate(p.endDate)} (Pay Date ${formatDate(p.payDate)}, Start ${formatDate(p.startDate)}, Payroll Num ${p.payrollNumber}${p.closedIndicator === 'Y' ? ', closed' : ''})`,
    })),
  );
  readonly lockedRows = computed(() => withTotals(this.locked()));
  readonly notLockedRows = computed(() => withTotals(this.notLocked()));
  readonly rowKey = (row: Record<string, unknown>): string => (row['totals'] ? 'totals' : String(row['employeeId']));
  readonly rowClass = (row: Record<string, unknown>): string => (row['totals'] ? 'font-semibold' : '');

  constructor() {
    this.api
      .years()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (years) => {
          this.years.set(years);
          if (years.length) this.setYear(String(years[0]));
        },
        error: () => undefined,
      });
  }

  setYear(year: string): void {
    this.year.set(year);
    this.period.set(undefined);
    this.periods.set([]);
    this.clearData();
    this.api
      .periods(Number(year))
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (periods) => this.periods.set(periods), error: () => undefined });
  }

  setPeriod(endDate: string): void {
    this.period.set(endDate);
    this.clearData();
  }

  /** Legacy Retrieve. */
  retrieve(): void {
    const date = this.period();
    this.notice.set(null);
    if (!date) {
      this.error.set(SELECT_PERIOD_MESSAGE);
      return;
    }
    this.error.set(null);
    this.loading.set(true);
    this.api
      .data(date)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (data) => {
          this.locked.set(data.locked);
          this.notLocked.set(data.notLocked);
          this.retrievedFor.set(date);
          if (!data.locked.length && !data.notLocked.length) this.error.set(NO_DATA_MESSAGE);
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The payroll could not be loaded.')),
      });
  }

  /** Legacy "Export Payroll File": the ADP file of the locked payroll, as a download. */
  exportFile(): void {
    const date = this.retrievedFor();
    if (!date || !this.locked().length) {
      this.error.set(NOTHING_TO_EXPORT_MESSAGE);
      return;
    }
    this.error.set(null);
    this.busy.set(true);
    this.api
      .file(date)
      .pipe(
        finalize(() => this.busy.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (file) => {
          downloadBlob(file.content, file.fileName, 'text/csv');
          this.notice.set('Export completed successfully.');
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The payroll file could not be created.')),
      });
  }

  /** Legacy "Export To Excel". */
  async exportExcel(): Promise<void> {
    const date = this.retrievedFor();
    if (!date || (!this.locked().length && !this.notLocked().length)) {
      this.error.set(NOTHING_TO_EXPORT_MESSAGE);
      return;
    }
    this.error.set(null);
    this.busy.set(true);
    try {
      await exportPayrollWorkbook(date, this.locked(), this.notLocked());
      this.notice.set('Excel export completed.');
    } catch {
      this.error.set('The workbook could not be created.');
    } finally {
      this.busy.set(false);
    }
  }

  /** Legacy Reset. */
  reset(): void {
    this.period.set(undefined);
    this.error.set(null);
    this.notice.set(null);
    this.clearData();
  }

  private clearData(): void {
    this.locked.set([]);
    this.notLocked.set([]);
    this.retrievedFor.set(null);
  }
}
