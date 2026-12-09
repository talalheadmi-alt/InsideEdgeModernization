import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** State Codes (/setup/states). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-states',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class StatesComponent {}
