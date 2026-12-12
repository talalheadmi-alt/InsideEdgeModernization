import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent, SelectFieldOption } from '../../../../shared/components/ui/select/select-field.component';
import { formatDate } from '../../../../shared/utils/format';
import { utilityErrorText } from '../../../utilities/utility-errors';
import { PRINT_BLOCKED_MESSAGE, escapeHtml, htmlTable, openPrintWindow } from '../../shared/print-window';
import { NO_RECORDS_MESSAGE, SELECT_WAREHOUSE_MESSAGE, ScrollingWarehouse } from '../../shared/scrolling-report.models';
import { ScrollingRefresh } from '../../shared/scrolling-refresh';
import { ScrollingToolbarComponent } from '../../shared/scrolling-toolbar.component';
import { CabinetContract, CabinetSearch, PendingCabinetAssembly } from '../models/pending-cabinet-assemblies.models';
import { PendingCabinetAssembliesApiService } from '../services/pending-cabinet-assemblies-api.service';
import { CabinetProductsDialogComponent, CabinetProductsDialogData } from './cabinet-products-dialog.component';

/** The legacy grid columns. */
export const CABINET_COLUMNS: DataTableColumn[] = [
  { key: 'materialId', label: 'Material ID' },
  { key: 'description', label: 'Description' },
  { key: 'productionOrderNumber', label: 'Production Order #' },
  { key: 'startDate', label: 'Start Date', kind: 'date' },
  { key: 'inventoried', label: 'Inventoried?' },
  { key: 'missingBackOrder', label: 'Missing/BO?' },
  { key: 'orderNumber', label: 'Order #', kind: 'integer' },
  { key: 'productTicketNumber', label: 'Prod Tkt #', kind: 'integer' },
  { key: 'clientContract', label: 'Client/Contract' },
  { key: 'siteName', label: 'Site Name' },
  { key: 'cityStateCountry', label: 'City, State, Country' },
];

/** Legacy search caption: "warehouse; Client Id: 5; Contract: C1". */
export function searchCaption(warehouse: string, search: CabinetSearch | null): string {
  if (!search) return '';
  let caption = warehouse;
  if (search.clientId) caption += `${caption ? '; ' : ''}Client Id: ${search.clientId}`;
  if (search.contractCode) caption += `; Contract: ${search.contractCode}`;
  return caption;
}

/**
 * Scrolling Reports > Pending Cabinet Assemblies (legacy ScrollingReport\PendingCabinetAssemblies). Retrieve lists the
 * open cabinet product tickets of the warehouse whose EFI install is on hold, optionally of one client and contract.
 * A client is accepted only with contracts (legacy "No Records found."); View Products shows a ticket's products.
 */
@Component({
  selector: 'app-pending-cabinet-assemblies',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, ScrollingToolbarComponent, SelectFieldComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  templateUrl: './pending-cabinet-assemblies.component.html',
})
export class PendingCabinetAssembliesComponent implements OnInit {
  private readonly api = inject(PendingCabinetAssembliesApiService);
  private readonly dialogs = inject(DialogService);
  private readonly navigation = inject(NavigationService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Pending Cabinet Assemblies';
  readonly columns = CABINET_COLUMNS;
  readonly rowKey = (row: Record<string, unknown>): string =>
    `${row['productTicketNumber']}|${row['materialId']}|${row['productionOrderNumber']}|${row['startDate']}`;

  readonly warehouses = signal<ScrollingWarehouse[]>([]);
  readonly refreshSeconds = signal(0);
  readonly canStopRefresh = signal(false);
  readonly warehouseId = signal<number | null>(null);
  readonly clientText = signal('');
  readonly clientId = signal(0);
  readonly contracts = signal<CabinetContract[]>([]);
  readonly contractCode = signal('');
  readonly cabinets = signal<PendingCabinetAssembly[]>([]);
  readonly retrievedSearch = signal<CabinetSearch | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly refresh = new ScrollingRefresh(this.destroyRef, () => this.load(true));

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('scrolling-reports/pending-cabinet-assemblies'));
  readonly rows = computed(() => this.cabinets() as unknown as Record<string, unknown>[]);
  readonly contractOptions = computed<SelectFieldOption[]>(() =>
    this.contracts().map((c) => ({ value: c.contractCode, label: `${c.contractCode} - ${c.contractName ?? ''} (${c.clientId} ${c.clientName})` })),
  );
  readonly caption = computed(() => {
    const search = this.retrievedSearch();
    const warehouse = this.warehouses().find((w) => w.whseId === search?.warehouseId)?.whseDesc ?? '';
    return searchCaption(warehouse, search);
  });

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

  selectWarehouse(warehouseId: number): void {
    this.warehouseId.set(warehouseId);
    this.clearRows();
  }

  onClientInput(event: Event): void {
    this.clientText.set((event.target as HTMLInputElement).value.replace(/\D/g, '').slice(0, 9));
  }

  /** Legacy txtClientID_Validating: a new client loads its contracts; a client without contracts is refused. */
  confirmClient(): void {
    const entered = Number(this.clientText() || 0);
    if (entered === this.clientId()) return;
    if (entered <= 0) {
      this.clientId.set(0);
      this.clientText.set('');
      this.contracts.set([]);
      this.contractCode.set('');
      this.clearRows();
      return;
    }
    this.api
      .contracts(entered)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (contracts) => {
          if (!contracts.length) {
            this.error.set(NO_RECORDS_MESSAGE);
            this.clientText.set(this.clientId() > 0 ? String(this.clientId()) : '');
            return;
          }
          this.error.set(null);
          this.clientId.set(entered);
          this.contracts.set(contracts);
          this.contractCode.set('');
          this.clearRows();
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The contracts could not be loaded.')),
      });
  }

  selectContract(contractCode: string): void {
    this.contractCode.set(contractCode);
    this.clearRows();
  }

  /** Legacy Retrieve. */
  retrieve(): void {
    if (!this.warehouseId()) {
      this.error.set(SELECT_WAREHOUSE_MESSAGE);
      return;
    }
    this.load(false);
  }

  /** Legacy Reset: clears the search and the grid. */
  reset(): void {
    this.warehouseId.set(null);
    this.clientText.set('');
    this.clientId.set(0);
    this.contracts.set([]);
    this.contractCode.set('');
    this.error.set(null);
    this.clearRows();
  }

  /** Legacy View Products. */
  viewProducts(row: Record<string, unknown>): void {
    const ticketNumber = Number(row['productTicketNumber']);
    this.dialogs.open<void, CabinetProductsDialogData>(CabinetProductsDialogComponent, { data: { ticketNumber }, size: 'xl', ariaLabel: 'View Products' });
  }

  /** Legacy Print Report: the grid of the last retrieve. */
  print(): void {
    if (!this.cabinets().length) {
      this.error.set(NO_RECORDS_MESSAGE);
      return;
    }
    const table = htmlTable(
      CABINET_COLUMNS.map((c) => c.label),
      this.cabinets().map((r) => [
        escapeHtml(r.materialId),
        escapeHtml(r.description),
        escapeHtml(r.productionOrderNumber),
        escapeHtml(formatDate(r.startDate)),
        escapeHtml(r.inventoried),
        escapeHtml(r.missingBackOrder),
        escapeHtml(r.orderNumber),
        escapeHtml(r.productTicketNumber),
        escapeHtml(r.clientContract),
        escapeHtml(r.siteName),
        escapeHtml(r.cityStateCountry),
      ]),
    );
    if (!openPrintWindow(this.title, `<h1>Pending Cabinet Assemblies for: ${escapeHtml(this.caption())}</h1>${table}`)) {
      this.error.set(PRINT_BLOCKED_MESSAGE);
    }
  }

  private load(automatic: boolean): void {
    const warehouseId = this.warehouseId();
    if (!warehouseId) return;
    const search: CabinetSearch = {
      warehouseId,
      clientId: this.clientId() || undefined,
      contractCode: (this.clientId() && this.contractCode()) || undefined,
    };
    if (!automatic) this.error.set(null);
    this.loading.set(true);
    this.api
      .search(search, automatic)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.cabinets.set(result.rows);
          this.retrievedSearch.set(search);
          this.error.set(result.rows.length ? null : NO_RECORDS_MESSAGE);
          if (!automatic) this.refresh.start(this.refreshSeconds());
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The pending cabinet assemblies could not be loaded.')),
      });
  }

  private clearRows(): void {
    this.refresh.clear();
    this.cabinets.set([]);
    this.retrievedSearch.set(null);
  }
}
