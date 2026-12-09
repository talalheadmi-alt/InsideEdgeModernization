import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Component,
  DestroyRef,
  ElementRef,
  HostListener,
  Input,
  OnInit,
  forwardRef,
  inject,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, of, switchMap, tap } from 'rxjs';
import { ButtonComponent } from '../../ui/button/button.component';
import { InputDirective } from '../../ui/input/input.directive';

export interface LookupOption {
  value: string | number;
  label: string;
}

/** Where a lookup gets its options. Kept generic so the control knows nothing about the API. */
export interface LookupSource {
  search(term: string): Observable<LookupOption[]>;
  /** The option of a stored value (to show its label). */
  resolve(value: string | number): Observable<LookupOption | null>;
}

let nextId = 0;

function sameValue(a: unknown, b: unknown): boolean {
  return a !== null && a !== undefined && b !== null && b !== undefined && String(a).trim() === String(b).trim();
}

/** Searchable dropdown (combobox) whose options come from the server. The form value is the option value. */
@Component({
  selector: 'app-lookup-select',
  imports: [ButtonComponent, InputDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => LookupSelectComponent), multi: true }],
  host: { class: 'block' },
  template: `
    <div class="relative">
      <input
        app-input
        type="text"
        role="combobox"
        autocomplete="off"
        className="pe-16"
        [id]="inputId"
        [value]="open ? query : displayText"
        [placeholder]="placeholder"
        [error]="error"
        [disabled]="disabled"
        [attr.aria-expanded]="open"
        [attr.aria-controls]="listId"
        aria-autocomplete="list"
        [attr.aria-activedescendant]="open && highlighted >= 0 ? listId + '-' + highlighted : null"
        [attr.aria-invalid]="error ? 'true' : null"
        (focus)="openList()"
        (input)="onInput($event)"
        (keydown)="onKeydown($event)"
      />
      <div class="absolute end-2 top-1/2 flex -translate-y-1/2 items-center gap-1">
        @if (value !== null && value !== undefined && value !== '' && !disabled) {
          <button
            app-button
            variant="unstyled"
            type="button"
            (click)="clear()"
            aria-label="Clear"
            data-testid="lookup-clear"
            class="flex size-7 cursor-pointer items-center justify-center rounded-md text-gray-400 hover:text-gray-700 dark:text-gray-400 dark:hover:text-gray-200"
          >
            <svg class="size-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true">
              <path d="M18 6L6 18M6 6l12 12" />
            </svg>
          </button>
        }
        <span class="pointer-events-none text-gray-500 dark:text-gray-400" aria-hidden="true">
          <svg class="size-4" viewBox="0 0 20 20" fill="none">
            <path d="M4.79 7.4L10 12.6l5.21-5.2" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" />
          </svg>
        </span>
      </div>

      @if (open) {
        <ul
          [id]="listId"
          role="listbox"
          class="custom-scrollbar absolute inset-x-0 top-full z-50 mt-1 max-h-60 overflow-y-auto rounded-xl border border-gray-200 bg-white p-1 shadow-theme-lg dark:border-gray-800 dark:bg-gray-900"
        >
          @if (loading) {
            <li class="px-3 py-2 text-sm text-gray-500 dark:text-gray-400">Searching...</li>
          } @else if (!options.length) {
            <li class="px-3 py-2 text-sm text-gray-500 dark:text-gray-400">No matches</li>
          }
          @for (option of options; track option.value; let i = $index) {
            <li
              [id]="listId + '-' + i"
              role="option"
              [attr.aria-selected]="isSelected(option)"
              (mousedown)="$event.preventDefault()"
              (click)="select(option)"
              (mouseenter)="highlighted = i"
              class="cursor-pointer rounded-lg px-3 py-2 text-sm"
              [class]="
                i === highlighted
                  ? 'bg-gray-100 text-gray-800 dark:bg-white/5 dark:text-white/90'
                  : 'text-gray-700 dark:text-gray-300'
              "
            >
              <span class="font-medium">{{ option.value }}</span>
              @if (option.label && option.label !== '' + option.value) {
                <span class="text-gray-500 dark:text-gray-400"> - {{ option.label }}</span>
              }
            </li>
          }
        </ul>
      }
    </div>
  `,
})
export class LookupSelectComponent implements ControlValueAccessor, OnInit {
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly host = inject(ElementRef<HTMLElement>);
  private readonly destroyRef = inject(DestroyRef);
  private readonly search$ = new Subject<string>();

  @Input({ required: true }) source!: LookupSource;
  @Input() inputId = `lookup-${++nextId}`;
  @Input() placeholder = 'Search...';
  @Input() error = false;

  readonly listId = `lookup-list-${nextId}`;
  value: string | number | null = null;
  label = '';
  query = '';
  open = false;
  loading = false;
  disabled = false;
  options: LookupOption[] = [];
  highlighted = -1;

  private onChange: (value: string | number | null) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  get displayText(): string {
    if (this.value === null || this.value === undefined || this.value === '') return '';
    return this.label && this.label !== String(this.value) ? `${this.value} - ${this.label}` : String(this.value);
  }

  ngOnInit(): void {
    this.search$
      .pipe(
        debounceTime(250),
        distinctUntilChanged(),
        tap(() => {
          this.loading = true;
          this.cdr.markForCheck();
        }),
        switchMap((term) => this.source.search(term).pipe(catchError(() => of([] as LookupOption[])))),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((options) => {
        this.options = options;
        this.loading = false;
        this.highlighted = options.findIndex((option) => this.isSelected(option));
        if (this.highlighted < 0 && options.length) this.highlighted = 0;
        this.cdr.markForCheck();
      });
  }

  writeValue(value: unknown): void {
    this.value = value === undefined || value === '' ? null : (value as string | number | null);
    this.label = '';
    this.cdr.markForCheck();
    if (this.value !== null && this.source) {
      const requested = this.value;
      this.source
        .resolve(requested)
        .pipe(catchError(() => of(null)), takeUntilDestroyed(this.destroyRef))
        .subscribe((option) => {
          if (option && sameValue(this.value, requested)) {
            this.label = option.label;
            this.cdr.markForCheck();
          }
        });
    }
  }

  registerOnChange(fn: (value: string | number | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
    this.cdr.markForCheck();
  }

  isSelected(option: LookupOption): boolean {
    return sameValue(option.value, this.value);
  }

  openList(): void {
    if (this.disabled || this.open) return;
    this.open = true;
    this.query = '';
    this.search$.next('');
    this.cdr.markForCheck();
  }

  onInput(event: Event): void {
    this.query = (event.target as HTMLInputElement).value;
    if (!this.open) this.open = true;
    this.search$.next(this.query.trim());
  }

  onKeydown(event: KeyboardEvent): void {
    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        if (!this.open) this.openList();
        this.highlighted = Math.min(this.options.length - 1, this.highlighted + 1);
        break;
      case 'ArrowUp':
        event.preventDefault();
        this.highlighted = Math.max(0, this.highlighted - 1);
        break;
      case 'Enter':
        if (this.open && this.highlighted >= 0 && this.options[this.highlighted]) {
          event.preventDefault();
          this.select(this.options[this.highlighted]);
        }
        break;
      case 'Escape':
        if (this.open) {
          event.preventDefault();
          event.stopPropagation();
          this.close();
        }
        break;
      case 'Tab':
        this.close();
        break;
    }
    this.cdr.markForCheck();
  }

  select(option: LookupOption): void {
    this.value = option.value;
    this.label = option.label;
    this.onChange(option.value);
    this.onTouched();
    this.close();
  }

  clear(): void {
    this.value = null;
    this.label = '';
    this.onChange(null);
    this.onTouched();
    this.cdr.markForCheck();
  }

  close(): void {
    this.open = false;
    this.query = '';
    this.highlighted = -1;
    this.cdr.markForCheck();
  }

  @HostListener('document:mousedown', ['$event'])
  onDocumentMouseDown(event: MouseEvent): void {
    if (this.open && !this.host.nativeElement.contains(event.target as Node)) {
      this.close();
      this.onTouched();
    }
  }
}
