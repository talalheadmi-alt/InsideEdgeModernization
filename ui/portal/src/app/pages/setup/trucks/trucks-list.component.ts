import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Maintain > Trucks (legacy menu "Trucks"). Placeholder: replaced by the screen's own component set. */
@Component({
  selector: 'app-trucks-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<p class="p-6 text-sm text-gray-500 dark:text-gray-400">Trucks</p>',
})
export class TrucksListComponent {}