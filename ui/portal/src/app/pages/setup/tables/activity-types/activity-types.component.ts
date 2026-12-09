import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Private Activity Types (/setup/activity-types). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-activity-types',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class ActivityTypesComponent {}
