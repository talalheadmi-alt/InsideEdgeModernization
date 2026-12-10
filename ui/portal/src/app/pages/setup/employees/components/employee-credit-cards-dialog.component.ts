import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Observable, filter, finalize, forkJoin } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { DateInputComponent } from '../../../../shared/components/form/date-input/date-input.component';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { toIsoDate } from '../../../../shared/utils/format';
import { CONFIRM_DELETE_MESSAGE } from '../../employee-phone-numbers/rules/employee-phone-numbers.rules';
import { DATE_RANGE_MESSAGE, MAX_DATE, MIN_DATE, dateRangeValidator, formatShortDate, same, todayValue } from '../rules/employee-form.rules';
import { EmployeesApiService } from '../services/employees-api.service';
import { EmployeeCodeOption, EmployeeCreditCard, EmployeeTabDialogData } from '../models/employees.models';

/** The legacy Credit Card Number cell (MaxInputLength 15). */
export const CREDIT_CARD_NUMBER_MAX_LENGTH = 15;
/** Legacy 844 (INVALID_DATE: Expiry date, Today's date). */
export const CARD_EXPIRED_MESSAGE = 'The Expiration Date must be later than today.';
/** Legacy 811 (DUPLICATE_RECORD: Credit Card). */
export const DUPLICATE_CARD_MESSAGE = 'The employee already has this credit card.';
const CONFLICT_MESSAGE = 'The credit card was changed by another user. The list was reloaded.';

/** Legacy ValidateCreditDetails: the expiration date is later than today (blank is checked separately). */
export function laterThanTodayValidator(today: () => string = todayValue): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const day = toIsoDate(control.value as string | null);
    return day && day <= toIsoDate(today()) ? { expired: true } : null;
  };
}

/**
 * The Credit Cards tab of the Employee form (legacy dgdCreditCards over emp_credit): Credit Card Type, Credit Card Number
 * (upper case, at most 15 characters) and Expiration Date (later than today). The type and number of a saved card are
 * read-only, so a saved card changes only its expiration date; the same type and number once per employee. Each add,
 * change and delete is saved at once. Read-only without Update.
 */
@Component({
  selector: 'app-employee-credit-cards-dialog',
  imports: [
    AlertComponent,
    ButtonComponent,
    DateInputComponent,
    DialogShellComponent,
    FormFieldComponent,
    InputDirective,
    ReactiveFormsModule,
    SelectFieldComponent,
    SpinnerComponent,
  ],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './employee-credit-cards-dialog.component.html',
})
export class EmployeeCreditCardsDialogComponent implements OnInit {
  private readonly api = inject(EmployeesApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  readonly data = inject<EmployeeTabDialogData>(DIALOG_DATA);

  readonly title = `Credit Cards: ${this.data.name}`;
  readonly canUpdate = this.data.canUpdate;
  readonly numberMaxLength = CREDIT_CARD_NUMBER_MAX_LENGTH;
  readonly minDate = MIN_DATE;
  readonly maxDate = MAX_DATE;
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly cards = signal<EmployeeCreditCard[]>([]);
  readonly types = signal<EmployeeCodeOption[]>([]);
  /** The card whose expiration date is being changed. */
  readonly editing = signal<string | null>(null);
  readonly typeOptions = computed(() => this.types().map((type) => ({ value: type.code.trim(), label: type.description })));

  readonly addForm = new FormGroup({
    creditCardTypeCode: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    creditCardNumber: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(CREDIT_CARD_NUMBER_MAX_LENGTH), (control: AbstractControl) => this.duplicateCheck(control)],
    }),
    expireDate: new FormControl<string | null>(null, { validators: [Validators.required, dateRangeValidator(), laterThanTodayValidator()] }),
  });
  readonly editExpireDate = new FormControl<string | null>(null, { validators: [Validators.required, dateRangeValidator(), laterThanTodayValidator()] });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    forkJoin({ cards: this.api.creditCards(this.data.employeeId), types: this.api.creditCardTypes() })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ cards, types }) => {
          this.cards.set(cards);
          this.types.set(types);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The credit cards could not be loaded.')),
      });
  }

  expires(card: EmployeeCreditCard): string {
    return formatShortDate(card.expireDate);
  }

  key(card: EmployeeCreditCard): string {
    return `${card.creditCardTypeCode.trim()}|${card.creditCardNumber.trim()}`;
  }

  dateError(control: AbstractControl): string | null {
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return 'Expiration Date is required.';
    if (errors['dateRange']) return DATE_RANGE_MESSAGE;
    if (errors['expired']) return CARD_EXPIRED_MESSAGE;
    return null;
  }

  addError(name: 'creditCardTypeCode' | 'creditCardNumber'): string | null {
    const control = this.addForm.controls[name];
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return `${name === 'creditCardTypeCode' ? 'Credit Card Type' : 'Credit Card Number'} is required.`;
    if (errors['maxlength']) return `Use at most ${CREDIT_CARD_NUMBER_MAX_LENGTH} characters.`;
    if (errors['duplicate']) return DUPLICATE_CARD_MESSAGE;
    return null;
  }

  setType(value: string): void {
    const control = this.addForm.controls.creditCardTypeCode;
    control.setValue(value);
    control.markAsTouched();
    this.addForm.controls.creditCardNumber.updateValueAndValidity();
  }

  /** The legacy Credit Card Number cell types upper case. */
  upperNumber(event: Event): void {
    const input = event.target as HTMLInputElement;
    const start = input.selectionStart;
    const end = input.selectionEnd;
    const value = input.value.toUpperCase();
    if (value !== input.value) {
      input.value = value;
      input.setSelectionRange(start, end);
    }
    this.addForm.controls.creditCardNumber.setValue(value);
  }

  add(): void {
    if (!this.canUpdate || this.busy()) return;
    this.addForm.markAllAsTouched();
    this.addForm.controls.creditCardNumber.updateValueAndValidity();
    if (this.addForm.invalid) return;
    const value = this.addForm.getRawValue();
    const request = this.api.addCreditCard(this.data.employeeId, {
      creditCardTypeCode: value.creditCardTypeCode.trim(),
      creditCardNumber: value.creditCardNumber.trim().toUpperCase(),
      expireDate: value.expireDate!,
    });
    this.run(request, 'The credit card was added.', () => this.addForm.reset());
  }

  startEdit(card: EmployeeCreditCard): void {
    if (!this.canUpdate || this.busy()) return;
    this.editing.set(this.key(card));
    this.editExpireDate.reset(card.expireDate);
  }

  cancelEdit(): void {
    this.editing.set(null);
  }

  saveEdit(card: EmployeeCreditCard): void {
    if (!this.canUpdate || this.busy()) return;
    this.editExpireDate.markAsTouched();
    if (this.editExpireDate.invalid) return;
    const request = this.api.updateCreditCard(this.data.employeeId, card.creditCardTypeCode.trim(), {
      creditCardNumber: card.creditCardNumber.trim(),
      expireDate: this.editExpireDate.value!,
      rowVersion: card.rowVersion,
    });
    this.run(request, 'Successfully saved changes.', () => this.editing.set(null));
  }

  remove(card: EmployeeCreditCard): void {
    if (!this.canUpdate || this.busy()) return;
    this.confirmations
      .confirm({ title: 'Delete credit card?', message: CONFIRM_DELETE_MESSAGE, confirmLabel: 'Delete', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() =>
        this.run(this.api.removeCreditCard(this.data.employeeId, card.creditCardTypeCode.trim(), card.rowVersion), 'The credit card was deleted.'),
      );
  }

  private run(request: Observable<unknown>, success: string, done?: () => void): void {
    this.busy.set(true);
    this.error.set(null);
    request
      .pipe(
        finalize(() => this.busy.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          done?.();
          this.toasts.success(success);
          this.load();
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.code === ProblemCodes.concurrencyConflict || problem.status === 404) {
            this.editing.set(null);
            this.load();
            this.error.set(CONFLICT_MESSAGE);
            return;
          }
          const messages = problem.code === ProblemCodes.validationFailed ? Object.values(problem.errors ?? {}).flat() : [];
          this.error.set(messages.length ? messages.join(' ') : problemMessage(problem, 'The credit card could not be saved.'));
        },
      });
  }

  /** Legacy CheckDuplicateCredit: the same type and number once per employee. */
  private duplicateCheck(control: AbstractControl): ValidationErrors | null {
    const number = String(control.value ?? '').trim();
    const type = this.addForm?.controls.creditCardTypeCode.value ?? '';
    if (!number || !type) return null;
    return this.cards().some((card) => same(card.creditCardTypeCode, type) && same(card.creditCardNumber, number)) ? { duplicate: true } : null;
  }
}
