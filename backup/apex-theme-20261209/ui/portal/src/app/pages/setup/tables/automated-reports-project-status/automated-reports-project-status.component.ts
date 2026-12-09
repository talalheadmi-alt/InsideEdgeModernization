import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Project Status Report (/setup/automated-reports/project-status). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-automated-reports-project-status',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class AutomatedReportsProjectStatusComponent {}
