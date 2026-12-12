import { DIALOG_DATA } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { DataTableCellDirective, DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { utilityErrorText } from '../../../utilities/utility-errors';
import { CabinetProduct } from '../models/pending-cabinet-assemblies.models';
import { PendingCabinetAssembliesApiService } from '../services/pending-cabinet-assemblies-api.service';

export interface CabinetProductsDialogData {
  ticketNumber: number;
}

/** The legacy View Products columns of the Pending Cabinet Assemblies screen. */
export const PRODUCT_COLUMNS: DataTableColumn[] = [
  { key: 'productId', label: 'Product ID' },
  { key: 'manufacturer', label: 'Manuf' },
  { key: 'owner', label: 'Owner' },
  { key: 'productType', label: 'Prod Type' },
  { key: 'ordered', label: 'Ordered', kind: 'integer' },
  { key: 'serials', label: 'Serial' },
];

/** Legacy CommonScreens\ViewProducts for a product ticket of the Pending Cabinet Assemblies grid. */
@Component({
  selector: 'app-cabinet-products-dialog',
  imports: [AlertComponent, DataTableCellDirective, DataTableComponent, DialogShellComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-dialog-shell [title]="'View Products - Prod Tkt # ' + data.ticketNumber" [footer]="false">
      @if (error()) {
        <app-alert variant="error" [message]="error()!" data-testid="products-error" />
      }
      <app-data-table [columns]="columns" [rows]="rows()" [loading]="loading()" emptyText="No products." [rowKey]="rowKey">
        <ng-template appDataTableCell="serials" let-value>
          <span class="whitespace-pre-line">{{ value }}</span>
        </ng-template>
      </app-data-table>
    </app-dialog-shell>
  `,
})
export class CabinetProductsDialogComponent implements OnInit {
  private readonly api = inject(PendingCabinetAssembliesApiService);
  private readonly destroyRef = inject(DestroyRef);
  readonly data = inject<CabinetProductsDialogData>(DIALOG_DATA);

  readonly columns = PRODUCT_COLUMNS;
  readonly rows = signal<Record<string, unknown>[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly rowKey = (row: Record<string, unknown>): string => `${row['productId']}|${row['manufacturer']}|${row['owner']}|${row['productType']}`;

  ngOnInit(): void {
    this.api
      .products(this.data.ticketNumber)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (products: CabinetProduct[]) => this.rows.set(products as unknown as Record<string, unknown>[]),
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The products could not be loaded.')),
      });
  }
}
