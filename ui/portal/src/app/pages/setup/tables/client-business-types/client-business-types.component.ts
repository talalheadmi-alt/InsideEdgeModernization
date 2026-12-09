import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Client Business Types (/setup/client-business-types). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-client-business-types',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class ClientBusinessTypesComponent {}
