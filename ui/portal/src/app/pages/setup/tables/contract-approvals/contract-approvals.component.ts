import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Contract Approval Codes (/setup/contract-approvals). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-contract-approvals',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class ContractApprovalsComponent {}
