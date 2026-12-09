import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Maintain > Employee Sales Quota (legacy menu "EmpSalesCommission"). Placeholder: replaced by the screen's own component set. */
@Component({
  selector: 'app-employee-sales-quota-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<p class="p-6 text-sm text-gray-500 dark:text-gray-400">Employee Sales Quota</p>',
})
export class EmployeeSalesQuotaListComponent {}