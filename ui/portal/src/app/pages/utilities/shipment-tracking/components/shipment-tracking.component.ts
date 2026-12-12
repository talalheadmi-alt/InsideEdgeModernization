import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { DateInputComponent } from '../../../../shared/components/form/date-input/date-input.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableCellDirective, DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatDate } from '../../../../shared/utils/format';
import { isoDay, utilityErrorText } from '../../utility-errors';
import { ShipmentTrackingRow, ShipmentTrackingSearch, TrackingCarrier, TrackingFailure } from '../models/shipment-tracking.models';
import { ShipmentTrackingApiService } from '../services/shipment-tracking-api.service';

/** Legacy btnRetrieve_Click text. */
export const NO_RECORDS_MESSAGE = 'No Records found for selected Period.';
/** Legacy btnUpdateTracking_Click text. */
export const NONE_SELECTED_MESSAGE = 'Please Select Tracking Numbers. Delivered and Error Status will not be tracked.';
/** Legacy Retrieve checks. */
export const FROM_DATE_MESSAGE = 'Select from date.';
export const RANGE_MESSAGE = 'To date should be greater than from date.';
export const TICKET_MESSAGE = 'Ticket number not valid.';
export const CLIENT_MESSAGE = 'Client Id not valid.';
/** Legacy exception code of a row whose carrier call failed. */
export const PROGRAM_ERROR = 'PROGRAM_ERROR';

const dateTime = (key: string, label: string): DataTableColumn => ({ key, label, kind: 'dateTime' });

/** The legacy ShipmentTracking.xaml grid columns. */
export const TRACKING_COLUMNS: DataTableColumn[] = [
  { key: 'selected', label: 'Select' },
  { key: 'orderNumber', label: 'Order #', kind: 'integer' },
  { key: 'ticketNumber', label: 'Ticket #', kind: 'integer' },
  { key: 'client', label: 'Client' },
  { key: 'contractCode', label: 'Contract' },
  { key: 'siteName', label: 'Site Name' },
  { key: 'storeNumber', label: 'Site Code' },
  dateTime('dueDate', 'Due Date'),
  { key: 'city', label: 'Ship To City/State' },
  { key: 'trackingNumber', label: 'Tracking #' },
  { key: 'carrierCode', label: 'Carrier' },
  { key: 'shipCode', label: 'Ship Code' },
  { key: 'shipDescription', label: 'Ship Description' },
  dateTime('shipDate', 'Ship Date'),
  { key: 'currentStatus', label: 'Current Status' },
  { key: 'trackIt', label: 'Track It?' },
  dateTime('statusDate', 'Status Date'),
  { key: 'lastLocation', label: 'Last Location' },
  dateTime('estimatedDeliveryDate', 'Est Delivery Date'),
  { key: 'deliveryLocation', label: 'Delivery Location' },
  { key: 'signatureName', label: 'Signature Name' },
  dateTime('lastUpdateDate', 'Last Update Date'),
  { key: 'exceptionCode', label: 'Exception' },
  { key: 'notes', label: 'Notes/Comments' },
  { key: 'deliveryAttempts', label: 'Delivery Attempts', kind: 'integer' },
];

/** The legacy defaults: from a week ago to yesterday. */
export function defaultDates(today = new Date()): { from: string; to: string } {
  const day = (offset: number): string => isoDay(new Date(today.getFullYear(), today.getMonth(), today.getDate() + offset));
  return { from: day(-7), to: day(-1) };
}

const keyOf = (ticketNumber: unknown, trackingNumber: unknown): string => `${ticketNumber}|${String(trackingNumber ?? '').trim()}`;

/**
 * Utilities > Shipment Tracking (legacy Acuative.Shipment.TrackService). Retrieve lists the shipped product tickets of
 * FedEx or UPS by ship date, product ticket, client and contract. Update Tracking asks the carrier for the checked
 * shipments that can still be tracked (Track It? YES), saves the replies and shows the grid again; a shipment the
 * carrier could not answer shows PROGRAM_ERROR, as in the legacy grid.
 */
@Component({
  selector: 'app-shipment-tracking',
  imports: [AlertComponent, ButtonComponent, DataTableCellDirective, DataTableComponent, DateInputComponent, FormsModule, InputDirective, PageBreadcrumbComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './shipment-tracking.component.html',
})
export class ShipmentTrackingComponent {
  private readonly api = inject(ShipmentTrackingApiService);
  private readonly navigation = inject(NavigationService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Shipment Tracking';
  readonly columns = TRACKING_COLUMNS;

  readonly carrier = signal<TrackingCarrier>('FED');
  readonly fromDate = signal(defaultDates().from);
  readonly toDate = signal(defaultDates().to);
  readonly ticketText = signal('');
  readonly clientText = signal('');
  readonly contractCode = signal('');

  readonly rows = signal<ShipmentTrackingRow[]>([]);
  readonly failures = signal<TrackingFailure[]>([]);
  readonly selected = signal<ReadonlySet<string>>(new Set());
  readonly retrievedSearch = signal<ShipmentTrackingSearch | null>(null);
  readonly loading = signal(false);
  readonly updating = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('utilities/shipment-tracking'));
  readonly heading = computed(() => {
    const search = this.retrievedSearch();
    return search ? `Shipments from ${formatDate(search.fromDate)} to ${formatDate(search.toDate)}` : 'Shipped Product Tickets';
  });
  /** The rows with the PROGRAM_ERROR of the shipments the carrier did not answer (shown, not saved). */
  readonly tableRows = computed(() => {
    const failed = new Map(this.failures().map((f) => [keyOf(f.ticketNumber, f.trackingNumber), f]));
    return this.rows().map((row) => {
      const failure = failed.get(keyOf(row.ticketNumber, row.trackingNumber));
      return failure?.code === PROGRAM_ERROR ? { ...row, exceptionCode: PROGRAM_ERROR, notes: failure.message } : row;
    }) as unknown as Record<string, unknown>[];
  });
  readonly allSelected = computed(() => this.rows().length > 0 && this.selected().size === this.rows().length);
  readonly rowKey = (row: Record<string, unknown>): string => keyOf(row['ticketNumber'], row['trackingNumber']);

  setCarrier(carrier: TrackingCarrier): void {
    this.carrier.set(carrier);
    this.clearRows();
  }

  /** The date picker emits "yyyy-MM-ddT00:00:00" or null; the search keeps yyyy-MM-dd. */
  onDate(field: 'fromDate' | 'toDate', value: string | null): void {
    this[field].set(value ? value.slice(0, 10) : '');
    this.clearRows();
  }

  onText(field: 'contractCode', event: Event): void {
    this[field].set((event.target as HTMLInputElement).value);
    this.clearRows();
  }

  onNumber(field: 'ticketText' | 'clientText', event: Event): void {
    this[field].set((event.target as HTMLInputElement).value.trim());
    this.clearRows();
  }

  /** Legacy Retrieve. */
  retrieve(): void {
    const search = this.buildSearch();
    if (!search) return;
    this.notice.set(null);
    this.failures.set([]);
    this.loading.set(true);
    this.api
      .search(search)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (rows) => {
          this.rows.set(rows);
          this.selected.set(new Set());
          this.retrievedSearch.set(search);
          if (!rows.length) this.error.set(NO_RECORDS_MESSAGE);
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The shipments could not be loaded.')),
      });
  }

  toggle(row: Record<string, unknown>, event: Event): void {
    const key = keyOf(row['ticketNumber'], row['trackingNumber']);
    const next = new Set(this.selected());
    if ((event.target as HTMLInputElement).checked) next.add(key);
    else next.delete(key);
    this.selected.set(next);
  }

  toggleAll(event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    this.selected.set(checked ? new Set(this.rows().map((r) => keyOf(r.ticketNumber, r.trackingNumber))) : new Set());
  }

  isSelected(row: Record<string, unknown>): boolean {
    return this.selected().has(keyOf(row['ticketNumber'], row['trackingNumber']));
  }

  /** Legacy Update Tracking: only checked rows with Track It? YES are tracked. */
  updateTracking(): void {
    const search = this.retrievedSearch();
    const keys = this.rows()
      .filter((r) => r.trackIt === 'YES' && r.trackingNumber && this.selected().has(keyOf(r.ticketNumber, r.trackingNumber)))
      .map((r) => ({ ticketNumber: r.ticketNumber, trackingNumber: r.trackingNumber!.trim() }));
    if (!search || !keys.length) {
      this.error.set(NONE_SELECTED_MESSAGE);
      return;
    }
    this.error.set(null);
    this.notice.set(null);
    this.updating.set(true);
    this.api
      .update(search, keys)
      .pipe(
        finalize(() => this.updating.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.rows.set(result.rows);
          this.failures.set(result.failures);
          this.selected.set(new Set());
          this.notice.set(`${result.tracked} shipment(s) tracked.`);
          if (result.failures.length) {
            this.error.set(result.failures.map((f) => `${f.trackingNumber} (ticket ${f.ticketNumber}): ${f.message}`).join(' '));
          }
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The shipments could not be tracked.')),
      });
  }

  /** Legacy Reset. */
  reset(): void {
    const dates = defaultDates();
    this.carrier.set('FED');
    this.fromDate.set(dates.from);
    this.toDate.set(dates.to);
    this.ticketText.set('');
    this.clientText.set('');
    this.contractCode.set('');
    this.error.set(null);
    this.notice.set(null);
    this.clearRows();
  }

  private buildSearch(): ShipmentTrackingSearch | null {
    const from = this.fromDate().trim();
    const to = this.toDate().trim();
    const ticket = this.ticketText();
    const client = this.clientText();
    const message = !from
      ? FROM_DATE_MESSAGE
      : to && from > to
        ? RANGE_MESSAGE
        : ticket && !/^\d{1,9}$/.test(ticket)
          ? TICKET_MESSAGE
          : client && !/^\d{1,9}$/.test(client)
            ? CLIENT_MESSAGE
            : null;
    this.error.set(message);
    if (message) return null;
    return {
      carrier: this.carrier(),
      fromDate: from,
      toDate: to || isoDay(new Date()),
      ticketNumber: ticket ? Number(ticket) : undefined,
      clientId: client ? Number(client) : undefined,
      contractCode: this.contractCode().trim() || undefined,
    };
  }

  private clearRows(): void {
    this.rows.set([]);
    this.failures.set([]);
    this.selected.set(new Set());
    this.retrievedSearch.set(null);
  }
}
