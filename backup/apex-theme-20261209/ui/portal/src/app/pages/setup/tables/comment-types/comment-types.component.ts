import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SetupTableComponent } from '../../setup-table/setup-table.component';

/** Comment Types (/setup/comment-types). Customize this table's list here; see SetupTableComponent. */
@Component({
  selector: 'app-comment-types',
  imports: [SetupTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents' },
  template: `<app-setup-table />`,
})
export class CommentTypesComponent {}
