import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Contact Types (/setup/contact-types). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-contact-types',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class ContactTypesComponent {}
