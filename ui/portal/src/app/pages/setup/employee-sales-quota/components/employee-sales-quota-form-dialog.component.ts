import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { filter } from 'rxjs';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DateInputComponent } from '../../../../shared/components/form/date-input/date-input.component';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { toIsoDate } from '../../../../shared/utils/format';
import { QuotaValues, SalesQuotaEmployee } from '../models/employee-sales-quota.models';
import {
  DATE_RANGE_MESSAGE,
  DISCARD_CHANGES_MESSAGE,
  DUPLICATE_DATE_MESSAGE,
  EFFECTIVE_DATE_CAPTION,
  FIRST_OF_MONTH_MESSAGE,
  MAX_DATE,
  MIN_DATE,
  QUOTA_AMOUNT_CAPTION,
  QUOTA_WHOLE_DIGITS,
  digitsMessage,
  fitsDigits,
  inDateRange,
  isFirstOfMonth,
  parseAmount,
  requiredMessage,
  sameDay,
} from '../rules/employee-sales-quota.rules';

export type QuotaDialogMode = 'create' | 'edit';

export interface QuotaFormDialogData {
  mode: QuotaDialogMode;
  employee: SalesQuotaEmployee;
  /** The row to edit, or the defaults of a new row (the legacy default Effective Date and an empty Quota Amount). */
  values: { effectiveDate: string; quotaAmount: number | null };
  /** The Effective Dates of the other rows of the grid: a date is used once (legacy 1034). */
  otherDates: string[];
}

type ControlName = 'effectiveDate' | 'quotaAmount';

/**
 * Add or edit one row of the quota grid (legacy dgEmpQuota row: Effective Date and Quota Amount). The row goes back to
 * the page; the page's Save writes it, like the legacy grid.
 */
@Component({
  selector: 'app-employee-sales-quota-form-dialog',
  imports: [AlertComponent, ButtonComponent, DateInputComponent, DialogShellComponent, FormFieldComponent, InputDirective, ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './employee-sales-quota-form-dialog.component.html',
})
export class EmployeeSalesQuotaFormDialogComponent {
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<QuotaValues>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<QuotaFormDialogData>(DIALOG_DATA);
  readonly minDate = MIN_DATE;
  readonly maxDate = MAX_DATE;
  readonly formError = signal<string | null>(null);

  readonly form = new FormGroup({
    effectiveDate: new FormControl<string | null>(null, { validators: [Validators.required, (control: AbstractControl) => this.dateCheck(control)] }),
    quotaAmount: new FormControl('', { nonNullable: true, validators: [Validators.required, (control: AbstractControl) => this.amountCheck(control)] }),
  });

  readonly title: string;

  constructor() {
    const employee = this.data.employee;
    const who = `${employee.employeeId} - ${employee.lastName}, ${employee.firstName}`;
    this.title = `${this.data.mode === 'create' ? 'Add Quota' : 'Edit Quota'}: ${who}`;
    const values = this.data.values;
    this.form.setValue(
      { effectiveDate: values.effectiveDate || null, quotaAmount: values.quotaAmount === null ? '' : String(values.quotaAmount) },
      { emitEvent: false },
    );
  }

  errorOf(name: ControlName): string | null {
    const control = this.form.controls[name];
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return requiredMessage(name === 'effectiveDate' ? EFFECTIVE_DATE_CAPTION : QUOTA_AMOUNT_CAPTION);
    if (errors['dateRange']) return DATE_RANGE_MESSAGE;
    if (errors['firstOfMonth']) return FIRST_OF_MONTH_MESSAGE;
    if (errors['duplicateDate']) return DUPLICATE_DATE_MESSAGE;
    if (errors['digits']) return digitsMessage(QUOTA_AMOUNT_CAPTION, QUOTA_WHOLE_DIGITS);
    return null;
  }

  /** Legacy key filter of the Quota Amount cell: digits, a decimal point and a minus sign. */
  filterAmount(event: Event): void {
    const input = event.target as HTMLInputElement;
    const filtered = input.value.replace(/[^\d.-]/g, '');
    if (filtered !== input.value) {
      input.value = filtered;
      this.form.controls.quotaAmount.setValue(filtered);
    }
  }

  requestClose(): void {
    if (!this.form.dirty) {
      this.dialogRef.close();
      return;
    }
    this.confirmations
      .confirm({ title: 'Discard changes?', message: DISCARD_CHANGES_MESSAGE, confirmLabel: 'Discard', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.dialogRef.close());
  }

  apply(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      this.formError.set('Check the highlighted fields.');
      return;
    }
    const value = this.form.getRawValue();
    this.dialogRef.close({ effectiveDate: `${toIsoDate(value.effectiveDate)}T00:00:00`, quotaAmount: parseAmount(value.quotaAmount)! });
  }

  private dateCheck(control: AbstractControl): ValidationErrors | null {
    const value = control.value as string | null;
    if (!value) return null;
    if (!inDateRange(value)) return { dateRange: true };
    if (!isFirstOfMonth(value)) return { firstOfMonth: true };
    return this.data.otherDates.some((other) => sameDay(other, value)) ? { duplicateDate: true } : null;
  }

  private amountCheck(control: AbstractControl): ValidationErrors | null {
    const value = String(control.value ?? '').trim();
    if (!value) return null;
    return fitsDigits(value, QUOTA_WHOLE_DIGITS) ? null : { digits: true };
  }
}
