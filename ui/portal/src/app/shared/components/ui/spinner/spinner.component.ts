import { ChangeDetectionStrategy, Component, Input } from '@angular/core';

export type SpinnerSize = 'xs' | 'sm' | 'md' | 'lg';

const SIZE_CLASSES: Record<SpinnerSize, string> = {
  xs: 'size-3.5',
  sm: 'size-4',
  md: 'size-6',
  lg: 'size-10',
};

/**
 * Loading indicator: a faint track with a growing, rotating arc. Inherits the text color (`text-*` on the host or a parent).
 * `lg` adds a soft glow and the label as visible text under the arc.
 */
@Component({
  selector: 'app-spinner',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'inline-flex flex-col items-center justify-center gap-3',
    role: 'status',
    '[attr.aria-label]': 'label',
  },
  template: `
    <span class="relative inline-flex items-center justify-center">
      @if (size === 'lg') {
        <span class="absolute inset-0 animate-ping rounded-full bg-current opacity-10 [animation-duration:1.8s]" aria-hidden="true"></span>
      }
      <svg [class]="'spinner-rotate ' + sizeClass + ' ' + className" viewBox="0 0 24 24" fill="none" aria-hidden="true">
        <circle cx="12" cy="12" r="9.5" stroke="currentColor" [attr.stroke-width]="strokeWidth" class="opacity-15"></circle>
        <circle cx="12" cy="12" r="9.5" stroke="currentColor" [attr.stroke-width]="strokeWidth" stroke-linecap="round" class="spinner-arc"></circle>
      </svg>
    </span>
    @if (size === 'lg' && showLabel) {
      <span class="text-theme-sm font-medium text-gray-500 dark:text-gray-400" aria-hidden="true">{{ label }}<span class="spinner-dots"></span></span>
    }
  `,
})
export class SpinnerComponent {
  @Input() size: SpinnerSize = 'md';
  @Input() label = 'Loading';
  @Input() className = '';
  /** Show the label under a `lg` spinner. */
  @Input() showLabel = true;

  get sizeClass(): string {
    return SIZE_CLASSES[this.size] ?? SIZE_CLASSES.md;
  }

  get strokeWidth(): number {
    return this.size === 'lg' ? 2 : 3;
  }
}
