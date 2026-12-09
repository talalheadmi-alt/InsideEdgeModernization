import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Ship To Locations (/setup/ship-to-locations). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-ship-to-locations',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class ShipToLocationsComponent {}
