import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Input,
  OnDestroy,
  ViewChild,
  forwardRef,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import flatpickr from 'flatpickr';
import { toIsoDate } from '../../../utils/format';
import { InputDirective } from '../../ui/input/input.directive';

/**
 * Date picker (flatpickr) for date-only API fields. The form value is "yyyy-MM-ddT00:00:00" (server local
 * time, no offset) or null; the input shows yyyy-mm-dd.
 */
@Component({
  selector: 'app-date-input',
  imports: [InputDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => DateInputComponent), multi: true }],
  host: { class: 'block' },
  template: `
    <div class="relative">
      <input
        #input
        app-input
        type="text"
        [id]="inputId"
        placeholder="yyyy-mm-dd"
        autocomplete="off"
        className="pe-10"
        [error]="error"
        [attr.aria-invalid]="error ? 'true' : null"
        (blur)="onTouched()"
      />
      <span class="pointer-events-none absolute end-3.5 top-1/2 -translate-y-1/2 text-gray-500 dark:text-gray-400" aria-hidden="true">
        <svg class="size-5" viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg">
          <path
            fill-rule="evenodd"
            clip-rule="evenodd"
            d="M8 2a.75.75 0 01.75.75v1h6.5v-1a.75.75 0 011.5 0v1h1.75A2.25 2.25 0 0120.75 6v13a2.25 2.25 0 01-2.25 2.25h-13A2.25 2.25 0 013.25 19V6A2.25 2.25 0 015.5 3.75h1.75v-1A.75.75 0 018 2zm0 3.25H5.5a.75.75 0 00-.75.75v2.25h14.5V6a.75.75 0 00-.75-.75H8zm11.25 4.5H4.75V19c0 .414.336.75.75.75h13a.75.75 0 00.75-.75V9.75z"
            fill="currentColor"
          />
        </svg>
      </span>
    </div>
  `,
})
export class DateInputComponent implements ControlValueAccessor, AfterViewInit, OnDestroy {
  @Input() inputId = '';
  @Input() minDate: string | null = null;
  @Input() maxDate: string | null = null;
  @Input() error = false;

  @ViewChild('input', { static: true }) input!: ElementRef<HTMLInputElement>;

  private picker?: flatpickr.Instance;
  private value = '';
  private onChange: (value: string | null) => void = () => undefined;
  onTouched: () => void = () => undefined;

  ngAfterViewInit(): void {
    this.picker = flatpickr(this.input.nativeElement, {
      dateFormat: 'Y-m-d',
      allowInput: true,
      minDate: this.minDate ?? undefined,
      maxDate: this.maxDate ?? undefined,
      defaultDate: this.value || undefined,
      onOpen: (_dates, _text, instance) => {
        // Above the dialog overlay.
        instance.calendarContainer.style.zIndex = '100000';
      },
      onChange: (_dates, text) => this.emit(text),
      onClose: () => this.onTouched(),
    });
  }

  ngOnDestroy(): void {
    this.picker?.destroy();
  }

  writeValue(value: unknown): void {
    this.value = typeof value === 'string' ? toIsoDate(value) : '';
    if (this.picker) {
      this.picker.setDate(this.value || '', false);
    } else if (this.input) {
      this.input.nativeElement.value = this.value;
    }
  }

  registerOnChange(fn: (value: string | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    if (this.input) this.input.nativeElement.disabled = isDisabled;
  }

  private emit(text: string): void {
    this.value = text;
    this.onChange(text ? `${text}T00:00:00` : null);
  }
}
