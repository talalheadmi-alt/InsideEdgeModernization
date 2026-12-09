import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Labor Class Codes (/setup/labor-classes). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-labor-classes',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class LaborClassesComponent {}
