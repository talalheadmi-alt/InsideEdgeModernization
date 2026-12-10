import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Maintain > Employees (legacy menu "Employee"). Placeholder: replaced by the screen's own component set. */
@Component({
  selector: 'app-employees-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<p class="p-6 text-sm text-gray-500 dark:text-gray-400">Employees</p>',
})
export class EmployeesListComponent {}