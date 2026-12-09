import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Maintain > Shift Template (legacy menu "EmpShiftTemplate"). Placeholder: replaced by the screen's own component set. */
@Component({
  selector: 'app-shift-templates-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<p class="p-6 text-sm text-gray-500 dark:text-gray-400">Shift Template</p>',
})
export class ShiftTemplatesListComponent {}