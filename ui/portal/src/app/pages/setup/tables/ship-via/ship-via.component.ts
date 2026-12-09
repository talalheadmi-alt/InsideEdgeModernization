import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Ship Via (/setup/ship-via). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-ship-via',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class ShipViaComponent {}
