import { ChangeDetectionStrategy, Component, EventEmitter, Input, Output } from '@angular/core';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';

/** Actions that end sessions. The page confirms and runs them. */
@Component({
  selector: 'app-danger',
  imports: [ButtonComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'block',
  },
  template: `
    <div class="flex flex-col gap-5 rounded-2xl border border-gray-200 bg-white p-5 lg:p-6 dark:border-gray-800 dark:bg-gray-900">
      <h4 class="text-lg font-semibold text-gray-800 dark:text-white/90">
        Danger Zone
      </h4>

      <div class="mt-1">
        <div class="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
          <div>
            <h4 class="mb-1 text-base font-medium text-gray-800 dark:text-white/90">
              Sign out of all devices
            </h4>
            <p class="text-sm text-gray-500 dark:text-gray-400">
              Ends your sessions in every browser and device where you are signed in, including this one.
            </p>
          </div>
          <div class="flex shrink-0 items-center">
            <button app-button variant="unstyled"
              type="button"
              (click)="signOutEverywhere.emit()"
              [disabled]="busy"
              data-testid="sign-out-everywhere"
              class="flex h-10 items-center justify-center gap-2 rounded-lg border border-red-300 px-4 py-2.5 text-sm font-medium text-red-500 shadow-theme-xs transition-colors cursor-pointer hover:bg-red-50 hover:text-red-600 disabled:cursor-not-allowed disabled:opacity-50 dark:border-red-500/40 dark:text-red-400 dark:hover:bg-red-500/10"
            >
              @if (busy) {
                <app-spinner size="sm" label="Signing out" />
              } @else {
                <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24" fill="none" class="size-5 rtl:rotate-180" aria-hidden="true">
                  <path d="M4 12h7.75M8 8l-3.998 4 3.997 4M9.75 4.996V4.25a1.5 1.5 0 011.5-1.5h6a1.5 1.5 0 011.5 1.5v15.5a1.5 1.5 0 01-1.5 1.5h-6a1.5 1.5 0 01-1.5-1.5V19" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"/>
                </svg>
              }
              <span>Sign out everywhere</span>
            </button>
          </div>
        </div>
      </div>
    </div>
  `,
})
export class DangerComponent {
  /** True while the sign-out runs. */
  @Input() busy = false;
  @Output() signOutEverywhere = new EventEmitter<void>();
}
