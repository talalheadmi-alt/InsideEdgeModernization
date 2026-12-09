import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Vendor Types (/setup/vendor-types). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-vendor-types',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class VendorTypesComponent {}
