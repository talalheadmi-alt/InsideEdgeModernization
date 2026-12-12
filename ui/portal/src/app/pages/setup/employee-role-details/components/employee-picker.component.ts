import { ChangeDetectionStrategy, Component, DestroyRef, EventEmitter, Input, Output, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, debounceTime, distinctUntilChanged, map, of, switchMap } from 'rxjs';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent, SelectFieldOption } from '../../../../shared/components/ui/select/select-field.component';
import { EmployeeRoleDetailsApiService } from '../services/employee-role-details-api.service';
import { EmployeeSearchResult, INVALID_EMPLOYEE_MESSAGE } from '../models/employee-role-details.models';

export type PickerMode = 'id' | 'name';

/**
 * The legacy employee search control of Employee Role Details: search by "Emp ID" (digits) or "Emp Name" (the start of
 * a last name, then pick a match). Emits the employee id; the page loads and checks it.
 */
@Component({
  selector: 'app-employee-picker',
  imports: [ButtonComponent, InputDirective, SelectFieldComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  template: `
    <div class="grid grid-cols-1 gap-3 sm:grid-cols-[10rem_1fr_auto] sm:items-end">
      <div>
        <p class="mb-1.5 text-sm font-medium text-gray-700 dark:text-gray-400">{{ label }}</p>
        <app-select-field [options]="modeOptions" [value]="mode()" [ariaLabel]="label + ' search by'" (valueChange)="setMode($event)" />
      </div>
      @if (mode() === 'id') {
        <div>
          <label class="mb-1.5 block text-sm font-medium text-gray-700 dark:text-gray-400" [for]="inputId + '-id'">Emp ID <span class="text-error-500" aria-hidden="true">*</span></label>
          <input
            app-input
            [id]="inputId + '-id'"
            type="text"
            inputmode="numeric"
            maxlength="10"
            className="text-end"
            [value]="idText()"
            (input)="onIdInput($event)"
            (keydown.enter)="$event.preventDefault(); pickId()"
            data-testid="picker-id"
          />
        </div>
        <button app-button size="lg" type="button" (click)="pickId()" [disabled]="disabled" data-testid="picker-find">Find</button>
      } @else {
        <div class="sm:col-span-2">
          <label class="mb-1.5 block text-sm font-medium text-gray-700 dark:text-gray-400" [for]="inputId + '-name'">Emp Name (last name)</label>
          <input app-input [id]="inputId + '-name'" type="search" autocomplete="off" placeholder="Type at least 3 letters" [value]="nameText()" (input)="onNameInput($event)" data-testid="picker-name" />
          @if (matchOptions().length) {
            <app-select-field class="mt-2" [options]="matchOptions()" ariaLabel="Matching employees" placeholder="Select an employee" (valueChange)="pickMatch($event)" />
          } @else if (nameText().trim().length >= 3) {
            <p class="mt-1.5 text-xs text-gray-500 dark:text-gray-400">There is no Employee of this Name.</p>
          }
        </div>
      }
    </div>
    @if (message()) {
      <p class="mt-1.5 text-xs text-error-500" data-testid="picker-error">{{ message() }}</p>
    }
  `,
})
export class EmployeePickerComponent {
  private readonly api = inject(EmployeeRoleDetailsApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly name$ = new Subject<string>();

  @Input() label = 'Employee';
  @Input() inputId = 'employee';
  @Input() disabled = false;
  @Output() picked = new EventEmitter<number>();

  readonly modeOptions: SelectFieldOption[] = [
    { value: 'id', label: 'Emp ID' },
    { value: 'name', label: 'Emp Name' },
  ];
  readonly mode = signal<PickerMode>('id');
  readonly idText = signal('');
  readonly nameText = signal('');
  readonly matches = signal<EmployeeSearchResult[]>([]);
  readonly message = signal<string | null>(null);
  readonly matchOptions = computed<SelectFieldOption[]>(() =>
    this.matches().map((m) => ({ value: String(m.employeeId), label: `${m.lastName} ${m.firstName} - ${m.employeeId}` })),
  );

  constructor() {
    // Legacy: the name list is looked up once three letters are typed.
    this.name$
      .pipe(
        debounceTime(300),
        map((text) => text.trim()),
        distinctUntilChanged(),
        switchMap((text) => (text.length >= 3 ? this.api.searchEmployees(text).pipe(catchError(() => of<EmployeeSearchResult[]>([]))) : of<EmployeeSearchResult[]>([]))),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((matches) => this.matches.set(matches));
  }

  setMode(value: string): void {
    this.mode.set(value === 'name' ? 'name' : 'id');
    this.idText.set('');
    this.nameText.set('');
    this.matches.set([]);
    this.message.set(null);
  }

  onIdInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const digits = input.value.replace(/\D/g, '').slice(0, 10);
    if (digits !== input.value) input.value = digits;
    this.idText.set(digits);
    this.message.set(null);
  }

  onNameInput(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.nameText.set(text);
    this.name$.next(text);
  }

  pickId(): void {
    const id = Number(this.idText());
    if (!Number.isInteger(id) || id <= 0 || id > 2147483647) {
      this.message.set(INVALID_EMPLOYEE_MESSAGE);
      return;
    }
    this.message.set(null);
    this.picked.emit(id);
  }

  /** Legacy: picking a name switches to "Emp ID" with the id filled in. */
  pickMatch(value: string): void {
    this.mode.set('id');
    this.idText.set(value);
    this.matches.set([]);
    this.nameText.set('');
    this.pickId();
  }
}
