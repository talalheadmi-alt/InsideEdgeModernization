import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Circuit Signaling Types (/setup/circuit-signaling-types). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-circuit-signaling-types',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class CircuitSignalingTypesComponent {}
