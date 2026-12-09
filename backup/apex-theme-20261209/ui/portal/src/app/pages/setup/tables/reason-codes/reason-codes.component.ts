import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Reason Codes (/setup/reason-codes). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-reason-codes',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class ReasonCodesComponent {}
