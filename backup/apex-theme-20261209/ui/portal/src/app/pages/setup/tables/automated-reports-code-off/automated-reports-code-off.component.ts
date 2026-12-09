import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Code Off Report (/setup/automated-reports/code-off). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-automated-reports-code-off',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class AutomatedReportsCodeOffComponent {}
