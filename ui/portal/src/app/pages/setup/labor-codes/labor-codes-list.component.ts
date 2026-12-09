import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Maintain > Labor Codes (legacy menu "Labor Codes"). Placeholder: replaced by the screen's own component set. */
@Component({
  selector: 'app-labor-codes-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<p class="p-6 text-sm text-gray-500 dark:text-gray-400">Labor Codes</p>',
})
export class LaborCodesListComponent {}