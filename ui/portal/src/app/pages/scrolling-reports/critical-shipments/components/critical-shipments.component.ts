import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableCellDirective, DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { formatDate, formatDateTime } from '../../../../shared/utils/format';
import { utilityErrorText } from '../../../utilities/utility-errors';
import { PRINT_BLOCKED_MESSAGE, escapeHtml, htmlTable, openPrintWindow } from '../../shared/print-window';
import { NO_DATA_MESSAGE, NO_WAREHOUSE_DATA_MESSAGE, SELECT_WAREHOUSE_MESSAGE, ScrollingWarehouse } from '../../shared/scrolling-report.models';
import { ScrollingRefresh } from '../../shared/scrolling-refresh';
import { ScrollingToolbarComponent } from '../../shared/scrolling-toolbar.component';
import { CriticalShipment } from '../models/critical-shipments.models';
import { CriticalShipmentsApiService } from '../services/critical-shipments-api.service';

const date = (key: string, label: string): DataTableColumn => ({ key, label, kind: 'date' });

/** The legacy grid columns (Escalation Ind and Hold Ind are hidden: they color the row). */
export const TODAY_COLUMNS: DataTableColumn[] = [
  { key: 'ticketNumber', label: 'Ticket #', kind: 'integer' },
  { key: 'orderNumber', label: 'Order #', kind: 'integer' },
  { key: 'orderType', label: 'Order Type' },
  { key: 'status', label: 'Status' },
  { key: 'stage', label: 'Stage?' },
  { key: 'siteName', label: 'Site Name' },
  { key: 'cityStateCountry', label: 'City State Country' },
  { key: 'shipVia', label: 'Ship Via' },
  { key: 'entryDate', label: 'Entry Date', kind: 'dateTime' },
  date('dueDate', 'Due Date'),
  date('calculatedShipDate', 'Calculated Ship Date'),
];
export const LATE_COLUMNS: DataTableColumn[] = [...TODAY_COLUMNS, { key: 'daysLate', label: 'Days Late', kind: 'integer' }];

/** Legacy row colors: an escalated ticket not on hold is red and bold. */
export const escalatedRow = (row: Record<string, unknown>): string => (row['escalated'] ? 'font-bold text-error-600 dark:text-error-400' : '');

/**
 * Scrolling Reports > Critical Shipments (legacy ScrollingReport\CriticalShipments). Retrieve lists the shipments of
 * the warehouse due today and the late ones; the screen refreshes itself every few minutes until a user allowed to
 * stops it. Stage? Yes is red and bold, an escalated ticket red and bold, and Days Late red.
 */
@Component({
  selector: 'app-critical-shipments',
  imports: [AlertComponent, ButtonComponent, DataTableCellDirective, DataTableComponent, PageBreadcrumbComponent, ScrollingToolbarComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  templateUrl: './critical-shipments.component.html',
})
export class CriticalShipmentsComponent implements OnInit {
  private readonly api = inject(CriticalShipmentsApiService);
  private readonly navigation = inject(NavigationService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Critical Shipments';
  readonly todayColumns = TODAY_COLUMNS;
  readonly lateColumns = LATE_COLUMNS;
  readonly rowClass = escalatedRow;
  readonly rowKey = (row: Record<string, unknown>): string => String(row['ticketNumber']);

  readonly warehouses = signal<ScrollingWarehouse[]>([]);
  readonly refreshSeconds = signal(0);
  readonly canStopRefresh = signal(false);
  readonly warehouseId = signal<number | null>(null);
  readonly today = signal<CriticalShipment[]>([]);
  readonly late = signal<CriticalShipment[]>([]);
  readonly retrievedAt = signal<string | null>(null);
  readonly retrievedWarehouse = signal<string>('');
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly refresh = new ScrollingRefresh(this.destroyRef, () => this.load(true));

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('scrolling-reports/critical-shipments'));
  readonly todayHeading = computed(() => `Shipments for Today: ${this.retrievedAt() ? formatDate(this.retrievedAt()) : ''}`);
  readonly todayRows = computed(() => this.today() as unknown as Record<string, unknown>[]);
  readonly lateRows = computed(() => this.late() as unknown as Record<string, unknown>[]);

  ngOnInit(): void {
    this.api
      .options()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (options) => {
          this.warehouses.set(options.warehouses);
          this.refreshSeconds.set(options.refreshSeconds);
          this.canStopRefresh.set(options.canStopRefresh);
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The warehouses could not be loaded.')),
      });
  }

  /** Legacy: choosing a warehouse retrieves at once. */
  selectWarehouse(warehouseId: number): void {
    this.warehouseId.set(warehouseId);
    this.refresh.clear();
    this.today.set([]);
    this.late.set([]);
    this.retrievedAt.set(null);
    this.load(false);
  }

  /** Legacy Retrieve. */
  retrieve(): void {
    if (!this.warehouseId()) {
      this.error.set(SELECT_WAREHOUSE_MESSAGE);
      return;
    }
    this.load(false);
  }

  /** Legacy Print Report: both grids of the last retrieve. */
  print(): void {
    if (!this.today().length && !this.late().length) {
      this.error.set(NO_DATA_MESSAGE);
      return;
    }
    const table = (rows: CriticalShipment[], late: boolean): string =>
      htmlTable(
        (late ? LATE_COLUMNS : TODAY_COLUMNS).map((c) => c.label),
        rows.map((r) => [
          escapeHtml(r.ticketNumber),
          escapeHtml(r.orderNumber),
          escapeHtml(r.orderType),
          escapeHtml(r.status),
          escapeHtml(r.stage),
          escapeHtml(r.siteName),
          escapeHtml(r.cityStateCountry),
          escapeHtml(r.shipVia),
          escapeHtml(formatDateTime(r.entryDate)),
          escapeHtml(formatDate(r.dueDate)),
          escapeHtml(formatDate(r.calculatedShipDate)),
          ...(late ? [escapeHtml(r.daysLate)] : []),
        ]),
      );
    const body =
      `<h1>Immediate Shipment for: ${escapeHtml(this.retrievedWarehouse())}</h1>` +
      `<h2>${escapeHtml(this.todayHeading())}</h2>${table(this.today(), false)}` +
      `<h2>Late Shipments</h2>${table(this.late(), true)}`;
    if (!openPrintWindow(this.title, body)) this.error.set(PRINT_BLOCKED_MESSAGE);
  }

  private load(automatic: boolean): void {
    const warehouseId = this.warehouseId();
    if (!warehouseId) return;
    if (!automatic) this.error.set(null);
    this.loading.set(true);
    this.api
      .get(warehouseId, automatic)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          if (warehouseId !== this.warehouseId()) return;
          this.today.set(result.today);
          this.late.set(result.late);
          this.retrievedAt.set(result.retrievedAt);
          this.retrievedWarehouse.set(this.warehouses().find((w) => w.whseId === warehouseId)?.whseDesc ?? '');
          this.error.set(result.today.length || result.late.length ? null : NO_WAREHOUSE_DATA_MESSAGE);
          if (!automatic) this.refresh.start(this.refreshSeconds());
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The shipments could not be loaded.')),
      });
  }
}
