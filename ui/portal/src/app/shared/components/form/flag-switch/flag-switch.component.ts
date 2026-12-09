import { ChangeDetectionStrategy, ChangeDetectorRef, Component, Input, forwardRef, inject } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { SwitchComponent } from '../../ui/switch/switch.component';

/**
 * Switch for legacy Y/N columns. The form value is 'Y' or 'N'; a stored value that is neither
 * (null, blank, another letter) is kept as it is until the user toggles the switch.
 */
@Component({
  selector: 'app-flag-switch',
  imports: [SwitchComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => FlagSwitchComponent), multi: true }],
  host: { class: 'flex items-center gap-3' },
  template: `
    <app-switch [checked]="checked" [disabled]="disabled" [ariaLabel]="label" (checkedChange)="toggle($event)" />
    <span class="text-sm text-gray-700 dark:text-gray-400">{{ label }}</span>
    @if (unusual) {
      <span class="text-xs text-warning-600 dark:text-warning-500">(stored: {{ raw || 'blank' }})</span>
    }
  `,
})
export class FlagSwitchComponent implements ControlValueAccessor {
  private readonly cdr = inject(ChangeDetectorRef);

  @Input() label = '';

  raw: string | null = null;
  disabled = false;
  private onChange: (value: string) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  get checked(): boolean {
    return (this.raw ?? '').trim().toUpperCase() === 'Y';
  }

  /** True when the stored value is not a plain Y or N. */
  get unusual(): boolean {
    const value = (this.raw ?? '').trim().toUpperCase();
    return value !== 'Y' && value !== 'N';
  }

  writeValue(value: unknown): void {
    this.raw = value === null || value === undefined ? null : String(value);
    this.cdr.markForCheck();
  }

  registerOnChange(fn: (value: string) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
    this.cdr.markForCheck();
  }

  toggle(checked: boolean): void {
    this.raw = checked ? 'Y' : 'N';
    this.onChange(this.raw);
    this.onTouched();
    this.cdr.markForCheck();
  }
}
