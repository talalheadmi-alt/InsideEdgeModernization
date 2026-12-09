import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Equipment Mounting (/setup/equipment-mountings). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-equipment-mountings',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class EquipmentMountingsComponent {}
