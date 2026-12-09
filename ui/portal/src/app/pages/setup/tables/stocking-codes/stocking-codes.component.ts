import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Stocking Codes (/setup/stocking-codes). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-stocking-codes',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class StockingCodesComponent {}
