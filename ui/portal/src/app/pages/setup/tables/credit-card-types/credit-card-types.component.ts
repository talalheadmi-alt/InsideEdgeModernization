import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Credit Card Types (/setup/credit-card-types). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-credit-card-types',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class CreditCardTypesComponent {}
