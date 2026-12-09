import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Service Types (/setup/service-types). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-service-types',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class ServiceTypesComponent {}
