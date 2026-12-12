import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { formatDateTime } from '../../../../shared/utils/format';
import { utilityErrorText } from '../../../utilities/utility-errors';
import { NO_DATA_MESSAGE, SELECT_WAREHOUSE_MESSAGE, ScrollingWarehouse } from '../../shared/scrolling-report.models';
import { ScrollingRefresh } from '../../shared/scrolling-refresh';
import { ScrollingToolbarComponent } from '../../shared/scrolling-toolbar.component';
import { OpenStagingTicket } from '../models/open-staging-tickets.models';
import { OpenStagingTicketsApiService } from '../services/open-staging-tickets-api.service';

/**
 * The legacy grid columns. The procedure returns no labor due date, so the legacy "Lab Due Date" column was always
 * blank and is not shown.
 */
export const STAGING_COLUMNS: DataTableColumn[] = [
  { key: 'orderNumber', label: 'Order #', kind: 'integer' },
  { key: 'productTicketNumber', label: 'Prod Ticket #', kind: 'integer' },
  { key: 'productDueDate', label: 'Prod Due Dt', kind: 'date' },
  { key: 'hold', label: 'Hold?' },
  { key: 'productStatus', label: 'Prod Status' },
  { key: 'testRoomDate', label: 'Prod to Test Room Dt', kind: 'date' },
  { key: 'laborTicketNumber', label: 'Lab Tkt #', kind: 'integer' },
  { key: 'office', label: 'Ofc' },
  { key: 'service', label: 'Service' },
  { key: 'clientContract', label: 'Client/Contract' },
  { key: 'siteName', label: 'Site Name' },
  { key: 'cityStateCountry', label: 'City/State/Country' },
  { key: 'scheduledTo', label: 'Scheduled To' },
  { key: 'scheduledDate', label: 'Sched Dt', kind: 'date' },
];

/** Legacy row colors: escalated red, otherwise due today or earlier blue. */
export const stagingRow = (row: Record<string, unknown>): string =>
  row['escalated'] ? 'text-error-600 dark:text-error-400' : row['overdue'] ? 'text-blue-light-600 dark:text-blue-light-400' : '';

/**
 * Scrolling Reports > Open Staging Tickets (legacy ScrollingReport\OpenStagingTickets, menu "Staging Tickets"). Retrieve
 * lists the open staging labor tickets of the warehouse's offices with their product ticket; the screen refreshes
 * itself every few minutes until a user allowed to stops it.
 */
@Component({
  selector: 'app-open-staging-tickets',
  imports: [AlertComponent, DataTableComponent, PageBreadcrumbComponent, ScrollingToolbarComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  templateUrl: './open-staging-tickets.component.html',
})
export class OpenStagingTicketsComponent implements OnInit {
  private readonly api = inject(OpenStagingTicketsApiService);
  private readonly navigation = inject(NavigationService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Staging Tickets';
  readonly columns = STAGING_COLUMNS;
  readonly rowClass = stagingRow;
  readonly rowKey = (row: Record<string, unknown>): string => `${row['laborTicketNumber']}|${row['productTicketNumber']}`;

  readonly warehouses = signal<ScrollingWarehouse[]>([]);
  readonly refreshSeconds = signal(0);
  readonly canStopRefresh = signal(false);
  readonly warehouseId = signal<number | null>(null);
  readonly tickets = signal<OpenStagingTicket[]>([]);
  readonly retrievedAt = signal<string | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly refresh = new ScrollingRefresh(this.destroyRef, () => this.load(true));

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('scrolling-reports/open-staging-tickets'));
  readonly rows = computed(() => this.tickets() as unknown as Record<string, unknown>[]);
  readonly warehouseName = computed(() => this.warehouses().find((w) => w.whseId === this.warehouseId())?.whseDesc ?? '');
  readonly retrievedText = computed(() => (this.retrievedAt() ? `Last refreshed: ${formatDateTime(this.retrievedAt())}` : ''));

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
    this.tickets.set([]);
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
          this.tickets.set(result.rows);
          this.retrievedAt.set(result.retrievedAt);
          this.error.set(result.rows.length ? null : NO_DATA_MESSAGE);
          if (!automatic) this.refresh.start(this.refreshSeconds());
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The staging tickets could not be loaded.')),
      });
  }
}
