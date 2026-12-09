import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Client Billing Frequency (/setup/client-billing-frequencies). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-client-billing-frequencies',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class ClientBillingFrequenciesComponent {}
