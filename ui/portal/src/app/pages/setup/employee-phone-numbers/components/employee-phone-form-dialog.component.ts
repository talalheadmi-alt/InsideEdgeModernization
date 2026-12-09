import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Observable, filter, finalize } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { EmployeePhoneNumbersApiService } from '../services/employee-phone-numbers-api.service';
import {
  CarrierLookup,
  EmployeePhone,
  EmployeePhoneEmployee,
  EmployeePhoneRequest,
  PhoneTypeLookup,
} from '../models/employee-phone-numbers.models';
import {
  DUPLICATE_PHONE_TYPE_MESSAGE,
  EXTENSION_MAX_LENGTH,
  NUMBER_MAX_LENGTH,
  PRIORITY_MESSAGE,
  isNorthAmerican,
  maskPlaceholder,
  phoneMatchesMask,
} from '../rules/employee-phone-numbers.rules';

export type EmployeePhoneDialogMode = 'create' | 'edit' | 'view';

export interface EmployeePhoneFormDialogData {
  mode: EmployeePhoneDialogMode;
  employee: EmployeePhoneEmployee;
  /** The phone to edit or view. */
  phone?: EmployeePhone;
  phoneTypes: PhoneTypeLookup[];
  carriers: CarrierLookup[];
  /** Type codes of the employee's other phone numbers: an employee has one number per type. */
  otherTypeCodes: string[];
}

export type EmployeePhoneFormDialogResult = { kind: 'saved'; phone: EmployeePhone } | { kind: 'reload' };

export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
const CONFLICT_MESSAGE = 'This phone number was changed by another user after you opened it. Reload the phone numbers to see the changes, then try again.';
/** The "NONE" option of the carrier list. */
export const NO_CARRIER = 'NONE';

type ControlName = 'typeCode' | 'number' | 'extension' | 'priority';

/** Add or edit one phone number of an employee (legacy EmpPhone grid row). Read-only without the Update permission. */
@Component({
  selector: 'app-employee-phone-form-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, FormFieldComponent, InputDirective, ReactiveFormsModule, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './employee-phone-form-dialog.component.html',
})
export class EmployeePhoneFormDialogComponent {
  private readonly api = inject(EmployeePhoneNumbersApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<EmployeePhoneFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<EmployeePhoneFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly numberMaxLength = NUMBER_MAX_LENGTH;
  readonly extensionMaxLength = EXTENSION_MAX_LENGTH;

  readonly saving = signal(false);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);

  readonly mask = (this.data.employee.phoneMask ?? '').trim();
  readonly placeholder = maskPlaceholder(this.mask);
  readonly typeOptions = this.data.phoneTypes.map((type) => ({ value: type.code, label: type.description }));
  readonly carrierOptions = [{ value: NO_CARRIER, label: 'NONE' }, ...this.data.carriers.map((carrier) => ({ value: String(carrier.carrierId), label: carrier.carrierName }))];

  readonly form = new FormGroup({
    typeCode: new FormControl('', { nonNullable: true, validators: [Validators.required, (control: AbstractControl) => this.duplicateType(control)] }),
    number: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(NUMBER_MAX_LENGTH), (control: AbstractControl) => this.maskCheck(control)],
    }),
    extension: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(EXTENSION_MAX_LENGTH)] }),
    carrier: new FormControl(NO_CARRIER, { nonNullable: true }),
    priority: new FormControl<number | null>(null, { validators: [Validators.min(0), Validators.max(255), Validators.pattern(/^\d+$/)] }),
  });

  readonly title = computed(() => {
    const employee = this.data.employee;
    const who = `${employee.employeeId} - ${employee.lastName}, ${employee.firstName}`;
    if (this.mode === 'create') return `New Phone Number: ${who}`;
    return `${this.mode === 'edit' ? 'Edit' : 'View'} Phone Number: ${who}`;
  });
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.data.phone?.lastUpdateDate));

  constructor() {
    const phone = this.data.phone;
    if (phone) {
      this.form.patchValue(
        {
          typeCode: phone.typeCode,
          number: phone.number,
          extension: phone.extension ?? '',
          carrier: phone.carrierId ? String(phone.carrierId) : NO_CARRIER,
          priority: phone.priority ?? null,
        },
        { emitEvent: false },
      );
    }
    if (this.readOnly) this.form.disable({ emitEvent: false });
    this.form.updateValueAndValidity({ emitEvent: false });
  }

  errorOf(name: ControlName, label: string): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return `${label} is required.`;
    if (errors['maxlength']) return `Use at most ${(errors['maxlength'] as { requiredLength: number }).requiredLength} characters.`;
    if (errors['duplicateType']) return DUPLICATE_PHONE_TYPE_MESSAGE;
    if (errors['phoneMask']) return `Enter a valid phone number. The format for this country is ${this.mask}.`;
    if (errors['min'] || errors['max'] || errors['pattern']) return PRIORITY_MESSAGE;
    return null;
  }

  setType(value: string): void {
    const control = this.form.controls.typeCode;
    control.setValue(value);
    control.markAsDirty();
    control.markAsTouched();
  }

  setCarrier(value: string): void {
    this.form.controls.carrier.setValue(value);
    this.form.controls.carrier.markAsDirty();
  }

  requestClose(): void {
    if (this.readOnly || !this.form.dirty) {
      this.dialogRef.close();
      return;
    }
    this.confirmations
      .confirm({ title: 'Discard changes?', message: DISCARD_CHANGES_MESSAGE, confirmLabel: 'Discard', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.dialogRef.close());
  }

  reload(): void {
    this.dialogRef.close({ kind: 'reload' });
  }

  save(): void {
    if (this.saving() || this.readOnly) return;
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      this.formError.set('Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    this.conflict.set(false);
    const payload = this.buildPayload();
    const phone = this.data.phone;
    const employeeId = this.data.employee.employeeId;
    const request: Observable<EmployeePhone> =
      this.mode === 'create' || !phone ? this.api.create(employeeId, payload) : this.api.update(employeeId, phone.phoneId, { ...payload, rowVersion: phone.rowVersion });
    this.saving.set(true);
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success('Successfully saved changes.');
          this.dialogRef.close({ kind: 'saved', phone: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /** The request body: text trimmed, blanks as null, "NONE" carrier as no carrier. */
  buildPayload(): EmployeePhoneRequest {
    const value = this.form.getRawValue();
    const extension = value.extension.trim();
    return {
      typeCode: value.typeCode,
      number: value.number.trim(),
      extension: extension ? extension : null,
      carrierId: value.carrier === NO_CARRIER ? null : Number(value.carrier),
      priority: value.priority === null || value.priority === ('' as unknown) ? null : Number(value.priority),
    };
  }

  private handleSaveError(error: unknown): void {
    const problem = toApiProblem(error);
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      const unmatched = applyProblemToForm(this.form, problem, { carrierId: 'carrier' });
      this.formError.set(unmatched.length ? unmatched.join(' ') : 'Check the highlighted fields.');
      return;
    }
    if (problem.code === ProblemCodes.concurrencyConflict || problem.status === 404) {
      this.conflict.set(true);
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'The phone number could not be saved. Try again.') + reference);
  }

  private duplicateType(control: AbstractControl): ValidationErrors | null {
    const code = String(control.value ?? '').trim().toUpperCase();
    return code && this.data.otherTypeCodes.some((other) => other.trim().toUpperCase() === code) ? { duplicateType: true } : null;
  }

  private maskCheck(control: AbstractControl): ValidationErrors | null {
    const value = String(control.value ?? '');
    if (!value.trim()) return null;
    return phoneMatchesMask(value, this.mask) ? null : { phoneMask: true };
  }

  /** True for countries whose numbers are stored with digits only (the hint mentions it). */
  get digitsOnly(): boolean {
    return isNorthAmerican(this.data.employee.country, this.data.employee.usTerritoryIndicator);
  }
}
