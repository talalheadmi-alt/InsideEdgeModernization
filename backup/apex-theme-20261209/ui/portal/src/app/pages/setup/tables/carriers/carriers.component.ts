import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Carriers (/setup/carriers). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-carriers',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class CarriersComponent {}
