import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Carrier Pic Codes (/setup/carrier-pic-codes). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-carrier-pic-codes',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class CarrierPicCodesComponent {}
