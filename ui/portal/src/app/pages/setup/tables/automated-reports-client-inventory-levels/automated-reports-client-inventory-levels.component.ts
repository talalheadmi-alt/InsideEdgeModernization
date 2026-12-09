import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Client Inventory Levels Report (/setup/automated-reports/client-inventory-levels). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-automated-reports-client-inventory-levels',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class AutomatedReportsClientInventoryLevelsComponent {}
