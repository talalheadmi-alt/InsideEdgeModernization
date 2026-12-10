import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { ProductsApiService } from '../services/products-api.service';
import { ProductHistoryDto } from '../models/products.models';

export interface ProductHistoryDialogData {
  productKey: number;
  productId: string;
  productDesc: string;
}

/** A column of the legacy Product History grid. */
export interface ProductHistoryColumn {
  label: string;
  value: (row: ProductHistoryDto) => string;
}

function text(value: string | number | null | undefined): string {
  return value === null || value === undefined ? '' : String(value).trim();
}

function price(value: number | null | undefined): string {
  return value === null || value === undefined ? '' : value.toFixed(2);
}

/** The columns of legacy btnProdHistory_Click, in its order and with its captions. */
export const PRODUCT_HISTORY_COLUMNS: readonly ProductHistoryColumn[] = [
  { label: 'Updated By', value: (r) => text(r.lastUpdatedBy) },
  { label: 'Updated Date', value: (r) => formatLegacyDateTime(r.lastUpdateDt) },
  { label: 'Old Active Ind', value: (r) => text(r.oldActiveInd) },
  { label: 'New Active Ind', value: (r) => text(r.newActiveInd) },
  { label: 'Old Serial Ind', value: (r) => text(r.oldSerialInd) },
  { label: 'New Serial Ind', value: (r) => text(r.newSerialInd) },
  { label: 'Old Inv Type', value: (r) => text(r.oldProdInvTypeCd) },
  { label: 'New Inv Type', value: (r) => text(r.newProdInvTypeCd) },
  { label: 'Old List Price', value: (r) => price(r.oldMfgListPrice) },
  { label: 'New List Price', value: (r) => price(r.newMfgListPrice) },
  { label: 'Old Bundle Ind', value: (r) => text(r.oldBundledProdInd) },
  { label: 'New Bundle Ind', value: (r) => text(r.newBundledProdInd) },
  { label: 'Old Count Ind', value: (r) => text(r.oldCountableInd) },
  { label: 'New Count Ind', value: (r) => text(r.newCountableInd) },
  { label: 'Merged to Product', value: (r) => text(r.mergedToProductId) },
  { label: 'Merged to Manuf', value: (r) => text(r.mergedToManufId) },
  { label: 'Old Tax Code Type', value: (r) => text(r.oldTaxCdType) },
  { label: 'New Tax Code Type', value: (r) => text(r.newTaxCdType) },
  { label: 'Old Maint Tax Code Type', value: (r) => text(r.oldMaintTaxCdType) },
  { label: 'New Maint Tax Code Type', value: (r) => text(r.newMaintTaxCdType) },
  { label: 'Old ARS Consumable Ind', value: (r) => text(r.oldProd360ConsumableInd) },
  { label: 'New ARS Consumable Ind', value: (r) => text(r.newProd360ConsumableInd) },
];

/** Product History popup (legacy btnProdHistory_Click with the TicketHistory grid): the changes saved in prod_chg. Read-only. */
@Component({
  selector: 'app-product-history-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './product-history-dialog.component.html',
})
export class ProductHistoryDialogComponent implements OnInit {
  private readonly api = inject(ProductsApiService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  readonly data = inject<ProductHistoryDialogData>(DIALOG_DATA);

  readonly title = `Product History of ${this.data.productId}`;
  readonly columns = PRODUCT_HISTORY_COLUMNS;
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly rows = signal<ProductHistoryDto[]>([]);

  ngOnInit(): void {
    this.api
      .history(this.data.productKey)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (rows) => this.rows.set(rows),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The product history could not be loaded.')),
      });
  }
}
