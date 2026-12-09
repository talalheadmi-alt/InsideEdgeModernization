import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Contract Coverage Codes (/setup/contract-coverages). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-contract-coverages',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class ContractCoveragesComponent {}
