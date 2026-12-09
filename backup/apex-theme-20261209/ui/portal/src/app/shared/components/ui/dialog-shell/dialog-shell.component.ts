import { DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, EventEmitter, Input, Output, inject } from '@angular/core';
import { ButtonComponent } from '../button/button.component';

/**
 * Frame of every dialog: title, optional description, close button, scrollable body and a footer.
 * Put the footer buttons in an element with the `dialogFooter` attribute.
 */
@Component({
  selector: 'app-dialog-shell',
  imports: [ButtonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  template: `
    <div
      class="flex max-h-[calc(100dvh-2rem)] flex-col overflow-hidden rounded-3xl border border-gray-200 bg-white shadow-theme-xl dark:border-gray-800 dark:bg-gray-900"
    >
      <div class="relative border-b border-gray-100 px-6 pt-6 pb-4 sm:px-8 dark:border-gray-800">
        <div class="pe-10 text-start">
          <h3 class="text-lg font-semibold text-gray-800 sm:text-xl dark:text-white/90" data-testid="dialog-title">{{ title }}</h3>
          @if (description) {
            <p class="mt-1 text-sm text-gray-500 dark:text-gray-400">{{ description }}</p>
          }
        </div>
        @if (showClose) {
          <button
            app-button
            variant="unstyled"
            type="button"
            (click)="close()"
            aria-label="Close"
            class="absolute end-4 top-4 flex size-9 cursor-pointer items-center justify-center rounded-full text-gray-400 hover:bg-gray-100 hover:text-gray-700 dark:text-gray-400 dark:hover:bg-gray-800 dark:hover:text-white"
          >
            <svg class="size-5" viewBox="0 0 20 20" fill="none" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">
              <path d="M15 5L5 15M5 5L15 15" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" />
            </svg>
          </button>
        }
      </div>

      <div class="custom-scrollbar min-h-0 flex-1 overflow-y-auto px-6 py-5 sm:px-8">
        <ng-content />
      </div>

      <div
        class="flex flex-col-reverse gap-3 border-t border-gray-100 px-6 py-4 sm:flex-row sm:items-center sm:justify-end sm:px-8 dark:border-gray-800"
        [class.hidden]="!footer"
      >
        <ng-content select="[dialogFooter]" />
      </div>
    </div>
  `,
})
export class DialogShellComponent {
  private readonly dialogRef = inject(DialogRef, { optional: true });

  @Input() title = '';
  @Input() description = '';
  @Input() showClose = true;
  /** False when the body has its own buttons (for example a form component), so no empty footer bar is shown. */
  @Input() footer = true;
  /** Emitted by the close button; the dialog closes unless a handler is attached. */
  @Output() closeRequest = new EventEmitter<void>();

  close(): void {
    if (this.closeRequest.observed) {
      this.closeRequest.emit();
    } else {
      this.dialogRef?.close();
    }
  }
}
