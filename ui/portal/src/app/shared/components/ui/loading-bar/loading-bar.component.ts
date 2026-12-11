import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { LoadingService } from '../../../../core/http/loading.interceptor';

/** Thin brand-colored bar across the top of the window while any HTTP request is in flight. */
@Component({
  selector: 'app-loading-bar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'pointer-events-none fixed inset-x-0 top-0 z-100000 block h-0.75' },
  template: `
    <div
      class="h-full overflow-hidden bg-brand-500/10 transition-opacity duration-300"
      [class.opacity-0]="!loading.busy()"
      [attr.aria-hidden]="!loading.busy()"
      role="progressbar"
      aria-label="Loading"
      data-testid="loading-bar"
    >
      @if (loading.busy()) {
        <div class="progress-indeterminate h-full w-full rounded-full bg-linear-to-r from-brand-400 via-brand-500 to-blue-light-400"></div>
      }
    </div>
  `,
})
export class LoadingBarComponent {
  protected readonly loading = inject(LoadingService);
}
