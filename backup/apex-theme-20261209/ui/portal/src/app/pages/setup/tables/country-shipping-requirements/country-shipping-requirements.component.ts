import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Country Shipping Requirements (/setup/country-shipping-requirements). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-country-shipping-requirements',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class CountryShippingRequirementsComponent {}
