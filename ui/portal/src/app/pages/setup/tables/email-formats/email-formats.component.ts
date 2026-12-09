import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Application Email Format (/setup/email-formats). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-email-formats',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class EmailFormatsComponent {}
