import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Compensation Types (/setup/compensation-types). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-compensation-types',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class CompensationTypesComponent {}
