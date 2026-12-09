import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Product Market Value Factor (/setup/product-market-value-factors). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-product-market-value-factors',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class ProductMarketValueFactorsComponent {}
