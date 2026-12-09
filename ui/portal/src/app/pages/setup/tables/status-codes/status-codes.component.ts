import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Status Codes (/setup/status-codes). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-status-codes',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class StatusCodesComponent {}
