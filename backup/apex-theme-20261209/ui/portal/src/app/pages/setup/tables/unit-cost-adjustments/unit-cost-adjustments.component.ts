import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Unit Cost Adjustment Codes (/setup/unit-cost-adjustments). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-unit-cost-adjustments',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class UnitCostAdjustmentsComponent {}
