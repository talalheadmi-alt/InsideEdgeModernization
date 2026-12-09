import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Maintain > Zip Code Assignment (legacy menu "Technician Area Assignment"). Placeholder: replaced by the screen's own component set. */
@Component({
  selector: 'app-zip-code-assignment-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<p class="p-6 text-sm text-gray-500 dark:text-gray-400">Zip Code Assignment</p>',
})
export class ZipCodeAssignmentListComponent {}