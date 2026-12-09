import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Line Number Options (/setup/line-number-options). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-line-number-options',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class LineNumberOptionsComponent {}
