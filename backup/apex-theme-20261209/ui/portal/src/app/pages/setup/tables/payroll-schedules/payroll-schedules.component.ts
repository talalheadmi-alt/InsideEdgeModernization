import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Payroll Schedules (/setup/payroll-schedules). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-payroll-schedules',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class PayrollSchedulesComponent {}
