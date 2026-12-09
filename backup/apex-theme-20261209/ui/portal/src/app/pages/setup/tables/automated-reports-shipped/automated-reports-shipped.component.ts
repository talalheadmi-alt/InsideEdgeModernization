import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Shipped Report (/setup/automated-reports/shipped). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-automated-reports-shipped',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class AutomatedReportsShippedComponent {}
