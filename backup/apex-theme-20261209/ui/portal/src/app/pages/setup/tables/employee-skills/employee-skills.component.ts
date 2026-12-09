import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Employee Skill Codes (/setup/employee-skills). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-employee-skills',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class EmployeeSkillsComponent {}
