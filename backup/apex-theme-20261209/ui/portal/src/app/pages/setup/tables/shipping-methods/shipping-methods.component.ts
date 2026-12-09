import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Shipping Methods (/setup/shipping-methods). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-shipping-methods',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class ShippingMethodsComponent {}
