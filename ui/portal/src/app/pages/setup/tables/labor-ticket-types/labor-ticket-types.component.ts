import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Labor Ticket Types (/setup/labor-ticket-types). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-labor-ticket-types',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class LaborTicketTypesComponent {}
