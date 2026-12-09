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

  private reposition?: () => void;
  private readonly stopEscapeWhileOpen = (event: KeyboardEvent): void => {
    if (event.key === 'Escape' && this.picker?.isOpen) event.stopPropagation();
  };

  ngAfterViewInit(): void {
    const input = this.input.nativeElement;
    // Inside a dialog the CDK overlay host is in the browser top layer, so the calendar must live in the pane.
    const pane = input.closest<HTMLElement>('.cdk-overlay-pane');

    this.picker = flatpickr(input, {
      dateFormat: 'Y-m-d',
      allowInput: true,
      minDate: this.minDate ?? undefined,
      maxDate: this.maxDate ?? undefined,
      defaultDate: this.value || undefined,
      ...(pane ? { appendTo: pane, position: (self: flatpickr.Instance) => this.placeInPane(self) } : {}),
      onOpen: (_dates, _text, instance) => {
        if (!pane) return;
        this.stopListening();
        const reposition = () => instance._positionCalendar();
        this.reposition = reposition;
        window.addEventListener('scroll', reposition, true);
        window.addEventListener('resize', reposition);
      },
      onChange: (_dates, text) => this.emit(text),
      onClose: () => {
        this.stopListening();
        this.onTouched();
      },
    });

    if (pane) {
      // Escape closes only the calendar, not the dialog.
      input.addEventListener('keydown', this.stopEscapeWhileOpen, true);
      this.picker.calendarContainer.addEventListener('keydown', this.stopEscapeWhileOpen, true);
    }
  }

  ngOnDestroy(): void {
    this.stopListening();
    this.input.nativeElement.removeEventListener('keydown', this.stopEscapeWhileOpen, true);
    this.picker?.destroy();
  }

  private stopListening(): void {
    if (!this.reposition) return;
    window.removeEventListener('scroll', this.reposition, true);
    window.removeEventListener('resize', this.reposition);
    this.reposition = undefined;
  }

  private placeInPane(self: flatpickr.Instance): void {
    const calendar = self.calendarContainer;
    const rect = this.input.nativeElement.getBoundingClientRect();
    const width = calendar.offsetWidth;
    const height = calendar.offsetHeight;
    const gap = 4;
    const below = window.innerHeight - rect.bottom;
    const above = rect.top;
    const placeAbove = below < height + gap && above > below;

    const top = placeAbove ? rect.top - height - gap : rect.bottom + gap;
    const maxLeft = Math.max(8, window.innerWidth - width - 8);
    const left = Math.min(Math.max(8, rect.left), maxLeft);

    const style = calendar.style;
    style.position = 'fixed';
    style.margin = '0';
    style.top = `${top}px`;
    style.left = `${left}px`;
    style.right = 'auto';
    style.pointerEvents = 'auto';
    calendar.classList.toggle('arrowTop', !placeAbove);
    calendar.classList.toggle('arrowBottom', placeAbove);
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
