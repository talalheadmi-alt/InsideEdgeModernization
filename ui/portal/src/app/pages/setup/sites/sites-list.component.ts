import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Maintain > Sites (legacy menu "Sites"). Placeholder: replaced by the screen's own component set. */
@Component({
  selector: 'app-sites-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<p class="p-6 text-sm text-gray-500 dark:text-gray-400">Sites</p>',
})
export class SitesListComponent {}