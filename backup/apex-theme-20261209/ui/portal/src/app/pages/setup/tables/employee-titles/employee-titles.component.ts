import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Employee Title Codes (/setup/employee-titles). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-employee-titles',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class EmployeeTitlesComponent {}
