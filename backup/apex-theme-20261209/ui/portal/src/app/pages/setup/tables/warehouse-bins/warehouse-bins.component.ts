import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Warehouse Bin Locations (/setup/warehouse-bins). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-warehouse-bins',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class WarehouseBinsComponent {}
