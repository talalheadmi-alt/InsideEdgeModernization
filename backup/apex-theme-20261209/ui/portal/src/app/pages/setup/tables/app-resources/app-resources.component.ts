import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Application Resources (/setup/app-resources). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-app-resources',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class AppResourcesComponent {}
