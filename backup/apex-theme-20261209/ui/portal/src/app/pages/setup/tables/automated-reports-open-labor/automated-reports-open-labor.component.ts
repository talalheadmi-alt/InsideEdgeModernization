import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Open Labor Report (/setup/automated-reports/open-labor). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-automated-reports-open-labor',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class AutomatedReportsOpenLaborComponent {}
