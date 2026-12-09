import { CdkConnectedOverlay, CdkOverlayOrigin, ConnectedPosition } from '@angular/cdk/overlay';
import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';

export type RowActionIcon = 'edit' | 'view' | 'deactivate' | 'delete';

export interface RowActionItem {
  id: string;
  label: string;
  icon: RowActionIcon;
  tone?: 'default' | 'danger';
  testId?: string;
  /** Shown but not selectable. */
  disabled?: boolean;
}

/** Three-dot actions menu for table rows. The panel renders in a CDK overlay, so table scroll areas never clip it. */
@Component({
  selector: 'app-row-actions-menu',
  imports: [CdkConnectedOverlay, CdkOverlayOrigin],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'inline-flex' },
  template: `
    <button
      type="button"
      cdkOverlayOrigin
      #origin="cdkOverlayOrigin"
      class="flex size-8 items-center justify-center rounded-lg text-gray-500 transition-colors hover:bg-gray-100 hover:text-gray-800 focus-visible:ring-2 focus-visible:ring-brand-500/40 focus-visible:outline-hidden dark:text-gray-400 dark:hover:bg-white/5 dark:hover:text-white/90"
      [class.bg-gray-100]="open()"
      [class.dark:bg-white/5]="open()"
      aria-haspopup="menu"
      [attr.aria-expanded]="open()"
      [attr.aria-label]="ariaLabel()"
      (click)="open.set(!open())"
      data-testid="row-menu"
    >
      <svg class="size-5" viewBox="0 0 20 20" fill="currentColor" aria-hidden="true">
        <circle cx="10" cy="4.5" r="1.5" />
        <circle cx="10" cy="10" r="1.5" />
        <circle cx="10" cy="15.5" r="1.5" />
      </svg>
    </button>

    <ng-template
      cdkConnectedOverlay
      [cdkConnectedOverlayOrigin]="origin"
      [cdkConnectedOverlayOpen]="open()"
      [cdkConnectedOverlayPositions]="positions"
      [cdkConnectedOverlayHasBackdrop]="true"
      cdkConnectedOverlayBackdropClass="cdk-overlay-transparent-backdrop"
      [cdkConnectedOverlayPush]="true"
      (backdropClick)="open.set(false)"
      (detach)="open.set(false)"
    >
      <div
        role="menu"
        class="min-w-44 rounded-xl border border-gray-200 bg-white p-1.5 shadow-theme-lg dark:border-gray-800 dark:bg-gray-900"
        (keydown.escape)="open.set(false)"
      >
        @for (item of items(); track item.id) {
          <button
            type="button"
            role="menuitem"
            [disabled]="item.disabled ?? false"
            class="flex w-full cursor-pointer items-center gap-2.5 rounded-lg px-3 py-2 text-start text-sm font-medium transition-colors disabled:cursor-not-allowed disabled:opacity-50"
            [class]="
              item.tone === 'danger'
                ? 'text-error-600 hover:bg-error-50 dark:text-error-500 dark:hover:bg-error-500/10'
                : 'text-gray-700 hover:bg-gray-100 dark:text-gray-300 dark:hover:bg-white/5'
            "
            [attr.data-testid]="item.testId ?? null"
            (click)="select(item)"
          >
            <svg class="size-4 shrink-0" [class.text-gray-500]="item.tone !== 'danger'" [class.dark:text-gray-400]="item.tone !== 'danger'" viewBox="0 0 20 20" fill="none" aria-hidden="true">
              @switch (item.icon) {
                @case ('edit') {
                  <path d="M12.5 4.17l3.33 3.33M3.75 16.25l.83-3.33L13.33 4.17a1.18 1.18 0 011.67 0l1.83 1.83a1.18 1.18 0 010 1.67l-8.75 8.75-3.33.83z" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" />
                }
                @case ('view') {
                  <path d="M1.67 10S4.58 4.58 10 4.58 18.33 10 18.33 10 15.42 15.42 10 15.42 1.67 10 1.67 10z" stroke="currentColor" stroke-width="1.5" stroke-linejoin="round" />
                  <circle cx="10" cy="10" r="2.5" stroke="currentColor" stroke-width="1.5" />
                }
                @case ('deactivate') {
                  <circle cx="10" cy="10" r="7.5" stroke="currentColor" stroke-width="1.5" />
                  <path d="M4.7 4.7l10.6 10.6" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" />
                }
                @case ('delete') {
                  <path d="M3.75 5.83h12.5M8.33 9.17v4.16M11.67 9.17v4.16M5 5.83l.63 9.1a1.67 1.67 0 001.66 1.56h5.42a1.67 1.67 0 001.66-1.56l.63-9.1M7.5 5.83V3.75h5v2.08" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" />
                }
              }
            </svg>
            {{ item.label }}
          </button>
        }
      </div>
    </ng-template>
  `,
})
export class RowActionsMenuComponent {
  readonly items = input.required<RowActionItem[]>();
  readonly ariaLabel = input('Row actions');
  readonly action = output<string>();

  readonly open = signal(false);
  readonly positions: ConnectedPosition[] = [
    { originX: 'end', originY: 'bottom', overlayX: 'end', overlayY: 'top', offsetY: 4 },
    { originX: 'end', originY: 'top', overlayX: 'end', overlayY: 'bottom', offsetY: -4 },
  ];

  select(item: RowActionItem): void {
    this.open.set(false);
    this.action.emit(item.id);
  }
}
