import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Inventory Tracking Codes (/setup/inventory-tracking-codes). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-inventory-tracking-codes',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class InventoryTrackingCodesComponent {}
