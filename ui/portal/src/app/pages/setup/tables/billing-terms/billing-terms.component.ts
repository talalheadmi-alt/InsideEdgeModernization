import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Billing Terms (/setup/billing-terms). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-billing-terms',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class BillingTermsComponent {}
