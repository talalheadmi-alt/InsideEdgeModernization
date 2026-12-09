import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Employee Phone Types (/setup/employee-phone-types). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-employee-phone-types',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class EmployeePhoneTypesComponent {}
