import { ChangeDetectionStrategy, Component, Input } from '@angular/core';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';
import { formatDate, formatDateTime, formatDecimal } from '../../../utils/format';
import { InputDirective } from '../../ui/input/input.directive';
import { TextareaDirective } from '../../ui/textarea/textarea.directive';
import { DateInputComponent } from '../date-input/date-input.component';
import { FlagSwitchComponent } from '../flag-switch/flag-switch.component';
import { FormFieldComponent } from '../form-field/form-field.component';
import { LookupSelectComponent } from '../lookup-select/lookup-select.component';
import { FormFieldConfig, fieldErrorMessage } from './dynamic-form.models';

/**
 * Renders a form from FormFieldConfig: inputs in a two-column grid, Y/N flags and checkboxes in an
 * "Options" section. Read-only fields (or the whole form with `readOnly`) are shown as text.
 */
@Component({
  selector: 'app-dynamic-form',
  imports: [ReactiveFormsModule, InputDirective, TextareaDirective, DateInputComponent, FlagSwitchComponent, FormFieldComponent, LookupSelectComponent],
  changeDetection: ChangeDetectionStrategy.Default,
  host: { class: 'block' },
  template: `
    <div [formGroup]="form" class="space-y-6">
      @if (mainFields.length) {
        <div class="grid grid-cols-1 gap-x-5 gap-y-4 sm:grid-cols-2">
          @for (field of mainFields; track field.name) {
            <div [class]="field.wide ? 'sm:col-span-2' : ''">
              @if (isEditable(field)) {
                <app-form-field
                  [label]="field.label"
                  [fieldId]="idFor(field)"
                  [required]="!!field.required"
                  [hint]="field.hint || ''"
                  [error]="errorFor(field)"
                >
                  @switch (field.kind) {
                    @case ('textarea') {
                      <textarea
                        app-textarea
                        rows="4"
                        [id]="idFor(field)"
                        [formControlName]="field.name"
                        [error]="!!errorFor(field)"
                        [attr.maxlength]="field.maxLength || null"
                      ></textarea>
                    }
                    @case ('integer') {
                      <input
                        app-input
                        type="number"
                        step="1"
                        [id]="idFor(field)"
                        [formControlName]="field.name"
                        [error]="!!errorFor(field)"
                        [attr.min]="field.min"
                        [attr.max]="field.max"
                      />
                    }
                    @case ('decimal') {
                      <input
                        app-input
                        type="number"
                        [step]="stepFor(field)"
                        [id]="idFor(field)"
                        [formControlName]="field.name"
                        [error]="!!errorFor(field)"
                      />
                    }
                    @case ('date') {
                      <app-date-input
                        [inputId]="idFor(field)"
                        [formControlName]="field.name"
                        [minDate]="field.minDate ?? null"
                        [maxDate]="field.maxDate ?? null"
                        [error]="!!errorFor(field)"
                      />
                    }
                    @case ('dateTime') {
                      <app-date-input
                        [inputId]="idFor(field)"
                        [formControlName]="field.name"
                        [minDate]="field.minDate ?? null"
                        [maxDate]="field.maxDate ?? null"
                        [error]="!!errorFor(field)"
                      />
                    }
                    @case ('lookup') {
                      <app-lookup-select
                        [inputId]="idFor(field)"
                        [formControlName]="field.name"
                        [source]="field.lookup!"
                        [error]="!!errorFor(field)"
                      />
                    }
                    @default {
                      <input
                        app-input
                        type="text"
                        [id]="idFor(field)"
                        [formControlName]="field.name"
                        [error]="!!errorFor(field)"
                        [attr.maxlength]="field.maxLength || null"
                      />
                    }
                  }
                </app-form-field>
              } @else {
                <div [attr.data-readonly-field]="field.name">
                  <p class="mb-1.5 text-sm font-medium text-gray-500 dark:text-gray-400">{{ field.label }}</p>
                  <p class="min-h-6 text-sm break-words whitespace-pre-line text-gray-800 dark:text-white/90">{{ display(field) }}</p>
                </div>
              }
            </div>
          }
        </div>
      }

      @if (optionFields.length) {
        <fieldset class="rounded-2xl border border-gray-200 p-4 dark:border-gray-800">
          <legend class="px-2 text-sm font-medium text-gray-700 dark:text-gray-400">Options</legend>
          <div class="grid grid-cols-1 gap-3 sm:grid-cols-2">
            @for (field of optionFields; track field.name) {
              @if (isEditable(field)) {
                @if (field.kind === 'flag') {
                  <app-flag-switch [formControlName]="field.name" [label]="field.label" />
                } @else {
                  <label class="flex cursor-pointer items-center gap-3 text-sm text-gray-700 dark:text-gray-400">
                    <input
                      type="checkbox"
                      [formControlName]="field.name"
                      class="size-4 rounded border-gray-300 text-brand-500 focus:ring-brand-500/20 dark:border-gray-700 dark:bg-gray-900"
                    />
                    {{ field.label }}
                  </label>
                }
              } @else {
                <div class="flex items-center justify-between gap-3 text-sm" [attr.data-readonly-field]="field.name">
                  <span class="text-gray-500 dark:text-gray-400">{{ field.label }}</span>
                  <span class="font-medium text-gray-800 dark:text-white/90">{{ display(field) }}</span>
                </div>
              }
            }
          </div>
        </fieldset>
      }
    </div>
  `,
})
export class DynamicFormComponent {
  @Input({ required: true }) form!: FormGroup;
  @Input() set fields(value: FormFieldConfig[]) {
    const visible = value.filter((field) => !field.hidden);
    this.mainFields = visible.filter((field) => field.kind !== 'flag' && field.kind !== 'checkbox');
    this.optionFields = visible.filter((field) => field.kind === 'flag' || field.kind === 'checkbox');
  }
  /** Values shown for read-only fields. */
  @Input() values: Record<string, unknown> = {};
  /** Show every field as text. */
  @Input() readOnly = false;
  @Input() idPrefix = 'field';

  mainFields: FormFieldConfig[] = [];
  optionFields: FormFieldConfig[] = [];

  isEditable(field: FormFieldConfig): boolean {
    return !this.readOnly && !field.readOnly && !!this.form.get(field.name);
  }

  idFor(field: FormFieldConfig): string {
    return `${this.idPrefix}-${field.name}`;
  }

  stepFor(field: FormFieldConfig): string {
    const scale = field.scale ?? 0;
    return scale > 0 ? (1 / 10 ** scale).toFixed(scale) : '1';
  }

  errorFor(field: FormFieldConfig): string | null {
    return fieldErrorMessage(this.form.get(field.name), field);
  }

  display(field: FormFieldConfig): string {
    const value = this.form.get(field.name)?.value ?? this.values[field.name];
    if (value === null || value === undefined || value === '') return '-';
    switch (field.kind) {
      case 'flag': {
        const flag = String(value).trim().toUpperCase();
        return flag === 'Y' ? 'Yes' : flag === 'N' ? 'No' : String(value);
      }
      case 'checkbox':
        return value === true ? 'Yes' : value === false ? 'No' : String(value);
      case 'date':
        return formatDate(String(value)) || String(value);
      case 'dateTime':
        return formatDateTime(String(value)) || String(value);
      case 'decimal':
        return formatDecimal(value as number | string, field.scale);
      default:
        return String(value);
    }
  }
}
