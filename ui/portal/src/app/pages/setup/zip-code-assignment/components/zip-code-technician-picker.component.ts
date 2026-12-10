import { ChangeDetectionStrategy, Component, DestroyRef, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, debounceTime, map, of, switchMap } from 'rxjs';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { ZipCodeAssignmentApiService } from '../services/zip-code-assignment-api.service';
import { TechnicianOption } from '../models/zip-code-assignment.models';
import { INVALID_TECHNICIAN_MESSAGE, technicianIdOf, technicianLabel } from '../rules/zip-code-assignment.rules';

/**
 * The legacy technician combo (multi-column cmbEmpList and mcmbReAssign): active technicians with Employee Id, Employee
 * Name, State and Zone. Digits search the start of the employee id (legacy), other text the last name; Enter on a full id
 * picks it. Emits the technician, or null when the text is cleared.
 */
@Component({
  selector: 'app-zip-code-technician-picker',
  imports: [InputDirective, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'relative block' },
  template: `
    <label [for]="inputId" class="mb-1.5 block text-sm font-medium text-gray-700 dark:text-gray-400">{{ label }}</label>
    <div class="relative">
      <input
        app-input
        [id]="inputId"
        type="text"
        autocomplete="off"
        role="combobox"
        [attr.aria-expanded]="open()"
        [attr.aria-controls]="inputId + '-list'"
        [disabled]="disabled"
        [error]="!!message()"
        placeholder="Employee Id or last name"
        maxlength="30"
        [value]="text()"
        (focus)="onFocus()"
        (input)="onInput($event)"
        (keydown)="onKeydown($event)"
        (blur)="close()"
        [attr.data-testid]="testId"
      />
      @if (loading()) {
        <app-spinner class="absolute end-3 top-3.5 text-brand-500" size="sm" label="Searching" />
      }
      @if (open() && matches().length) {
        <ul
          [id]="inputId + '-list'"
          role="listbox"
          class="custom-scrollbar absolute start-0 z-30 mt-1 max-h-72 w-full min-w-[22rem] overflow-auto rounded-lg border border-gray-200 bg-white py-1 text-sm shadow-theme-lg dark:border-gray-800 dark:bg-gray-900"
        >
          <li class="grid grid-cols-[5.5rem_1fr_3rem_3rem] gap-2 px-3 py-1 text-xs font-medium text-gray-500 dark:text-gray-400" aria-hidden="true">
            <span>Employee Id</span><span>Employee Name</span><span>State</span><span class="text-end">Zone</span>
          </li>
          @for (option of matches(); track option.employeeId; let i = $index) {
            <li
              role="option"
              [attr.aria-selected]="i === active()"
              class="grid cursor-pointer grid-cols-[5.5rem_1fr_3rem_3rem] gap-2 px-3 py-1.5 text-gray-700 hover:bg-gray-50 dark:text-gray-300 dark:hover:bg-white/[0.04]"
              [class]="i === active() ? 'bg-brand-50 dark:bg-brand-500/10' : ''"
              (mousedown)="$event.preventDefault(); pick(option)"
              [attr.data-testid]="testId + '-option-' + option.employeeId"
            >
              <span class="text-end tabular-nums">{{ option.employeeId }}</span>
              <span class="truncate">{{ option.employeeName }}</span>
              <span>{{ option.state }}</span>
              <span class="text-end tabular-nums">{{ option.zone }}</span>
            </li>
          }
        </ul>
      }
    </div>
    @if (message()) {
      <p class="mt-1.5 text-xs text-error-500" role="alert" [attr.data-testid]="testId + '-error'">{{ message() }}</p>
    }
  `,
})
export class ZipCodeTechnicianPickerComponent implements OnChanges {
  private readonly api = inject(ZipCodeAssignmentApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly search$ = new Subject<string>();

  @Input() label = 'Employee';
  @Input() inputId = 'zip-technician';
  @Input() testId = 'technician';
  @Input() disabled = false;
  /** The technician shown in the box (set by the page; null clears the text). */
  @Input() value: TechnicianOption | null = null;
  @Output() picked = new EventEmitter<TechnicianOption | null>();

  readonly text = signal('');
  readonly matches = signal<TechnicianOption[]>([]);
  readonly open = signal(false);
  readonly active = signal(-1);
  readonly loading = signal(false);
  readonly message = signal<string | null>(null);

  constructor() {
    this.search$
      .pipe(
        debounceTime(250),
        map((text) => text.trim()),
        switchMap((text) => {
          this.loading.set(true);
          return this.api.technicians(technicianIdOf(text) !== null ? String(technicianIdOf(text)) : text).pipe(catchError(() => of<TechnicianOption[]>([])));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((matches) => {
        this.loading.set(false);
        this.matches.set(matches);
        this.active.set(matches.length ? 0 : -1);
      });
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['value']) {
      this.text.set(this.value ? technicianLabel(this.value) : '');
      this.message.set(null);
    }
  }

  onFocus(): void {
    this.open.set(true);
    if (!this.matches().length) this.search$.next(this.value ? '' : this.text());
  }

  onInput(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.text.set(text);
    this.message.set(null);
    this.open.set(true);
    if (!text.trim() && this.value) this.picked.emit(null);
    this.search$.next(text);
  }

  onKeydown(event: KeyboardEvent): void {
    const count = this.matches().length;
    if (event.key === 'ArrowDown' && count) {
      event.preventDefault();
      this.open.set(true);
      this.active.set((this.active() + 1) % count);
    } else if (event.key === 'ArrowUp' && count) {
      event.preventDefault();
      this.active.set((this.active() - 1 + count) % count);
    } else if (event.key === 'Escape') {
      this.close();
    } else if (event.key === 'Enter') {
      event.preventDefault();
      this.confirm();
    }
  }

  /** Enter: the highlighted match, or the technician of a typed employee id (legacy 814 when there is none). */
  confirm(): void {
    const id = technicianIdOf(this.text());
    const exact = this.matches().find((m) => m.employeeId === id);
    if (exact) {
      this.pick(exact);
      return;
    }
    const highlighted = this.open() ? this.matches()[this.active()] : undefined;
    if (highlighted && id === null) {
      this.pick(highlighted);
      return;
    }
    if (id === null) {
      if (this.text().trim()) this.message.set(INVALID_TECHNICIAN_MESSAGE);
      return;
    }
    this.loading.set(true);
    this.api
      .technician(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (technician) => {
          this.loading.set(false);
          this.pick(technician);
        },
        error: () => {
          this.loading.set(false);
          this.message.set(INVALID_TECHNICIAN_MESSAGE);
        },
      });
  }

  pick(technician: TechnicianOption): void {
    this.text.set(technicianLabel(technician));
    this.message.set(null);
    this.open.set(false);
    this.picked.emit(technician);
  }

  close(): void {
    this.open.set(false);
  }
}
