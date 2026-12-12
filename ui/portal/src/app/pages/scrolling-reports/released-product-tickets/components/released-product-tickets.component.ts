import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, finalize } from 'rxjs';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { toApiProblem } from '../../../../core/http/api-problem';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableCellDirective, DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatDateTime } from '../../../../shared/utils/format';
import { formatToMask } from '../../../../shared/utils/input-mask';
import { utilityErrorText } from '../../../utilities/utility-errors';
import { PRINT_BLOCKED_MESSAGE, openPrintWindow } from '../../shared/print-window';
import { NO_DATA_MESSAGE, SELECT_WAREHOUSE_MESSAGE, ScrollingWarehouse } from '../../shared/scrolling-report.models';
import { ScrollingRefresh } from '../../shared/scrolling-refresh';
import { ScrollingToolbarComponent } from '../../shared/scrolling-toolbar.component';
import { PickingTicket, ReleasedProductTicket } from '../models/released-product-tickets.models';
import { ReleasedProductTicketsApiService } from '../services/released-product-tickets-api.service';
import { after5PmHtml, pickingTicketsHtml } from './released-reports';

/** The legacy menu name (permission of Print Picking Tickets and Reprint). */
export const RELEASED_PRODUCT_TICKETS_MENU = 'Released Product Tickets';
/** Legacy message 236: Print Picking Tickets with no released ticket. */
export const NOTHING_RELEASED_MESSAGE = 'No data is changed.';
/** Legacy message 20001 (also the API's conflict detail). */
export const DATA_CHANGED_MESSAGE = 'The data has been updated by other user.Please reload the data.';
/** Shown when Reprint is clicked without a selected ticket. */
export const SELECT_TICKET_MESSAGE = 'Select a ticket to reprint.';

/** The legacy grid columns (Phone Mask and Escalation Ind are hidden). */
export const RELEASED_COLUMNS: DataTableColumn[] = [
  { key: 'select', label: 'Select' },
  { key: 'orderNumber', label: 'Order #', kind: 'integer' },
  { key: 'ticketNumber', label: 'Ticket #', kind: 'integer' },
  { key: 'status', label: 'Status' },
  { key: 'stage', label: 'Stage?' },
  { key: 'sitePhone', label: 'Site Phone #' },
  { key: 'clientContract', label: 'Client/Contract' },
  { key: 'siteName', label: 'Site Name' },
  { key: 'cityStateCountry', label: 'City  State  Country' },
  { key: 'shipVia', label: 'Ship Via' },
  { key: 'entryDate', label: 'Entry Date/Time', kind: 'dateTime' },
  { key: 'dueDate', label: 'Due Date', kind: 'date' },
];

/** Legacy row colors: an escalated ticket is red. */
export const releasedRow = (row: Record<string, unknown>): string => (row['escalated'] ? 'text-error-600 dark:text-error-400' : '');

/**
 * Scrolling Reports > Released Product Tickets (legacy ScrollingReport\ReleasedProductTickets). Retrieve lists the
 * released and picked product tickets of the warehouse and refreshes itself. Print Picking Tickets (Update) sets the
 * released tickets to Picked and prints a picking ticket for each; Reprint (Update) prints the selected ticket again;
 * Print 5 PM Report prints the tickets released but not yet shipped.
 */
@Component({
  selector: 'app-released-product-tickets',
  imports: [AlertComponent, ButtonComponent, DataTableCellDirective, DataTableComponent, PageBreadcrumbComponent, ScrollingToolbarComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  templateUrl: './released-product-tickets.component.html',
})
export class ReleasedProductTicketsComponent implements OnInit {
  private readonly api = inject(ReleasedProductTicketsApiService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly navigation = inject(NavigationService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Released Product Tickets';
  readonly columns = RELEASED_COLUMNS;
  readonly rowClass = releasedRow;
  readonly rowKey = (row: Record<string, unknown>): string => String(row['ticketNumber']);

  readonly warehouses = signal<ScrollingWarehouse[]>([]);
  readonly refreshSeconds = signal(0);
  readonly canStopRefresh = signal(false);
  readonly canUpdate = signal(false);
  readonly warehouseId = signal<number | null>(null);
  readonly tickets = signal<ReleasedProductTicket[]>([]);
  readonly selectedTicket = signal<number | null>(null);
  readonly retrievedAt = signal<string | null>(null);
  readonly loading = signal(false);
  readonly printing = signal(false);
  readonly error = signal<string | null>(null);
  readonly refresh = new ScrollingRefresh(this.destroyRef, () => this.load(true));

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('scrolling-reports/released-product-tickets'));
  readonly warehouseName = computed(() => this.warehouses().find((w) => w.whseId === this.warehouseId())?.whseDesc ?? '');
  readonly rows = computed(
    () => this.tickets().map((t) => ({ ...t, sitePhone: formatToMask(t.sitePhone, t.phoneMask) })) as unknown as Record<string, unknown>[],
  );
  readonly retrievedText = computed(() => (this.retrievedAt() ? formatDateTime(this.retrievedAt()) : ''));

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
    this.permissions
      .levelOf(RELEASED_PRODUCT_TICKETS_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));
  }

  /** Legacy: choosing a warehouse retrieves at once. */
  selectWarehouse(warehouseId: number): void {
    this.warehouseId.set(warehouseId);
    this.refresh.clear();
    this.tickets.set([]);
    this.selectedTicket.set(null);
    this.retrievedAt.set(null);
    this.load(false);
  }

  select(row: Record<string, unknown>): void {
    this.selectedTicket.set(Number(row['ticketNumber']));
  }

  isSelected(row: Record<string, unknown>): boolean {
    return this.selectedTicket() === Number(row['ticketNumber']);
  }

  /** Legacy Retrieve. */
  retrieve(): void {
    if (!this.warehouseId()) {
      this.error.set(SELECT_WAREHOUSE_MESSAGE);
      return;
    }
    this.load(false);
  }

  /** Legacy Print Picking Tickets: picks every released ticket, prints them and reloads the grid. */
  printPickingTickets(): void {
    const warehouseId = this.requireWarehouse();
    if (!warehouseId) return;
    this.runPrint(this.api.printPickingTickets(warehouseId), NOTHING_RELEASED_MESSAGE, true);
  }

  /** Legacy Reprint: the selected ticket with its current status; nothing changes. */
  reprint(): void {
    const warehouseId = this.requireWarehouse();
    if (!warehouseId) return;
    const ticket = this.selectedTicket();
    if (!ticket) {
      this.error.set(SELECT_TICKET_MESSAGE);
      return;
    }
    this.runPrint(this.api.reprint(warehouseId, ticket), NO_DATA_MESSAGE, false);
  }

  /** Legacy Print 5 PM Report. */
  print5PmReport(): void {
    const warehouseId = this.requireWarehouse();
    if (!warehouseId) return;
    this.error.set(null);
    this.printing.set(true);
    this.api
      .after5PmReport(warehouseId)
      .pipe(
        finalize(() => this.printing.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (tickets) => {
          if (!tickets.length) {
            this.error.set(NO_DATA_MESSAGE);
            return;
          }
          if (!openPrintWindow('The 5:00 PM Report', after5PmHtml(this.warehouseName(), tickets))) this.error.set(PRINT_BLOCKED_MESSAGE);
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The 5 PM report could not be loaded.')),
      });
  }

  private runPrint(request: Observable<PickingTicket[]>, emptyMessage: string, reload: boolean): void {
    this.error.set(null);
    this.printing.set(true);
    request
      .pipe(
        finalize(() => this.printing.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (tickets) => {
          if (!tickets.length) {
            this.error.set(emptyMessage);
            return;
          }
          if (!openPrintWindow('Picking Tickets', pickingTicketsHtml(tickets))) this.error.set(PRINT_BLOCKED_MESSAGE);
          if (reload) this.load(false);
        },
        error: (error: unknown) => {
          const conflict = toApiProblem(error).status === 409;
          this.error.set(conflict ? DATA_CHANGED_MESSAGE : utilityErrorText(error, 'The picking tickets could not be printed.'));
        },
      });
  }

  private requireWarehouse(): number | null {
    const warehouseId = this.warehouseId();
    if (!warehouseId) this.error.set(SELECT_WAREHOUSE_MESSAGE);
    return warehouseId;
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
          if (!result.rows.some((t) => t.ticketNumber === this.selectedTicket())) this.selectedTicket.set(null);
          if (!result.rows.length) this.error.set(NO_DATA_MESSAGE);
          else if (automatic) this.error.set(null);
          if (!automatic) this.refresh.start(this.refreshSeconds());
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The released tickets could not be loaded.')),
      });
  }
}
