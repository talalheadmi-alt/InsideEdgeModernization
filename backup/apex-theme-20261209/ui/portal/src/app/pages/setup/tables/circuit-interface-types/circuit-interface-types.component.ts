import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Circuit Interface Types (/setup/circuit-interface-types). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-circuit-interface-types',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class CircuitInterfaceTypesComponent {}
