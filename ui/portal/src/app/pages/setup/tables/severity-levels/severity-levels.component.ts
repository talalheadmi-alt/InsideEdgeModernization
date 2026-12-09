import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Severity Levels (/setup/severity-levels). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-severity-levels',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class SeverityLevelsComponent {}
