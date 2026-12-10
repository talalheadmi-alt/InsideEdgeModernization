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
import { PercentageValues, QuotaPercentageKey, SalesQuotaEmployee } from '../models/employee-sales-quota.models';
import {
  DATE_RANGE_MESSAGE,
  DISCARD_CHANGES_MESSAGE,
  DOLLARS_CAPTION,
  DUPLICATE_PERCENTAGE_MESSAGE,
  EFFECTIVE_DATE_CAPTION,
  MAXIMUM_CAPTION,
  MAX_DATE,
  MINIMUM_CAPTION,
  MIN_DATE,
  PERCENTAGE_WHOLE_DIGITS,
  digitsMessage,
  fitsDigits,
  inDateRange,
  keyOf,
  parseAmount,
  requiredMessage,
} from '../rules/employee-sales-quota.rules';

export interface PercentageDialogData {
  employee: SalesQuotaEmployee;
  values: PercentageValues;
  /** The keys of the other rows: a key is used once (legacy 1038). */
  otherKeys: QuotaPercentageKey[];
  /** The number of rows of the grid: a changed Effective Date applies to all of them. */
  rowCount: number;
}

type AmountControl = 'minimumPercentage' | 'maximumPercentage' | 'dollarsPerPercentagePoint';
type ControlName = AmountControl | 'effectiveDate';

const CAPTIONS: Record<ControlName, string> = {
  minimumPercentage: MINIMUM_CAPTION,
  maximumPercentage: MAXIMUM_CAPTION,
  dollarsPerPercentagePoint: DOLLARS_CAPTION,
  effectiveDate: EFFECTIVE_DATE_CAPTION,
};

/**
 * Edit one row of the quota percentages grid (legacy dgPercentage row). The row goes back to the page; a changed
 * Effective Date is copied to every row there, like the legacy grid. The page's Save writes the rows.
 */
@Component({
  selector: 'app-employee-sales-quota-percentage-dialog',
  imports: [AlertComponent, ButtonComponent, DateInputComponent, DialogShellComponent, FormFieldComponent, InputDirective, ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './employee-sales-quota-percentage-dialog.component.html',
})
export class EmployeeSalesQuotaPercentageDialogComponent {
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<PercentageValues>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<PercentageDialogData>(DIALOG_DATA);
  readonly minDate = MIN_DATE;
  readonly maxDate = MAX_DATE;
  readonly duplicateMessage = DUPLICATE_PERCENTAGE_MESSAGE;
  readonly formError = signal<string | null>(null);

  readonly form = new FormGroup(
    {
      minimumPercentage: this.amountControl(),
      maximumPercentage: this.amountControl(),
      dollarsPerPercentagePoint: this.amountControl(),
      effectiveDate: new FormControl<string | null>(null, {
        validators: [Validators.required, (control: AbstractControl) => (control.value && !inDateRange(control.value as string) ? { dateRange: true } : null)],
      }),
    },
    { validators: (group: AbstractControl) => this.duplicateKey(group) },
  );

  readonly title: string;

  constructor() {
    const employee = this.data.employee;
    this.title = `Edit Quota Percentage: ${employee.employeeId} - ${employee.lastName}, ${employee.firstName}`;
    const values = this.data.values;
    this.form.setValue(
      {
        minimumPercentage: String(values.minimumPercentage),
        maximumPercentage: String(values.maximumPercentage),
        dollarsPerPercentagePoint: String(values.dollarsPerPercentagePoint),
        effectiveDate: values.effectiveDate || null,
      },
      { emitEvent: false },
    );
  }

  errorOf(name: ControlName): string | null {
    const control = this.form.controls[name];
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return requiredMessage(CAPTIONS[name]);
    if (errors['dateRange']) return DATE_RANGE_MESSAGE;
    if (errors['digits']) return digitsMessage(CAPTIONS[name], PERCENTAGE_WHOLE_DIGITS);
    return null;
  }

  /** Legacy 1038, shown once the key fields were touched. */
  get duplicate(): boolean {
    return !!this.form.errors?.['duplicateKey'] && (this.form.touched || this.form.dirty);
  }

  /** Legacy key filter of the percentage cells: digits, a decimal point and a minus sign. */
  filterAmount(name: AmountControl, event: Event): void {
    const input = event.target as HTMLInputElement;
    const filtered = input.value.replace(/[^\d.-]/g, '');
    if (filtered !== input.value) {
      input.value = filtered;
      this.form.controls[name].setValue(filtered);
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
      this.formError.set(this.form.errors?.['duplicateKey'] && this.controlsValid() ? DUPLICATE_PERCENTAGE_MESSAGE : 'Check the highlighted fields.');
      return;
    }
    const value = this.form.getRawValue();
    this.dialogRef.close({
      minimumPercentage: parseAmount(value.minimumPercentage)!,
      maximumPercentage: parseAmount(value.maximumPercentage)!,
      dollarsPerPercentagePoint: parseAmount(value.dollarsPerPercentagePoint)!,
      effectiveDate: `${toIsoDate(value.effectiveDate)}T00:00:00`,
    });
  }

  private controlsValid(): boolean {
    return Object.values(this.form.controls).every((control) => control.valid);
  }

  private amountControl(): FormControl<string> {
    return new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        (control: AbstractControl) => (String(control.value ?? '').trim() && !fitsDigits(String(control.value), PERCENTAGE_WHOLE_DIGITS) ? { digits: true } : null),
      ],
    });
  }

  private duplicateKey(group: AbstractControl): ValidationErrors | null {
    const value = (group as FormGroup).getRawValue() as Record<AmountControl, string>;
    const minimum = parseAmount(value.minimumPercentage);
    const maximum = parseAmount(value.maximumPercentage);
    const dollars = parseAmount(value.dollarsPerPercentagePoint);
    if (minimum === null || maximum === null || dollars === null) return null;
    const key = keyOf({ minimumPercentage: minimum, maximumPercentage: maximum, dollarsPerPercentagePoint: dollars });
    return this.data.otherKeys.some((other) => keyOf(other) === key) ? { duplicateKey: true } : null;
  }
}
