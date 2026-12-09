import { ChangeDetectionStrategy, Component, Input } from '@angular/core';

/** Label, required mark, hint and error message around one form control. */
@Component({
  selector: 'app-form-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  template: `
    <label [attr.for]="fieldId" class="mb-1.5 block text-sm font-medium text-gray-700 dark:text-gray-400">
      {{ label }}
      @if (required) {
        <span class="text-error-500" aria-hidden="true">*</span>
      }
    </label>
    <ng-content />
    @if (error) {
      <p role="alert" class="mt-1.5 text-sm text-error-500 dark:text-error-400" [attr.data-error-for]="fieldId">{{ error }}</p>
    } @else if (hint) {
      <p class="mt-1.5 text-xs text-gray-500 dark:text-gray-400">{{ hint }}</p>
    }
  `,
})
export class FormFieldComponent {
  @Input() label = '';
  @Input() fieldId = '';
  @Input() required = false;
  @Input() hint = '';
  @Input() error: string | null = null;
}
