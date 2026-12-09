import { AbstractControl, FormControl, FormGroup, ValidationErrors, ValidatorFn } from '@angular/forms';
import { serverError } from '../../../utils/form-errors';
import { toIsoDate } from '../../../utils/format';
import { LookupSource } from '../lookup-select/lookup-select.component';

export type FormFieldKind = 'text' | 'textarea' | 'integer' | 'decimal' | 'flag' | 'checkbox' | 'date' | 'dateTime' | 'lookup';

/** One field of a generic form. Built by feature adapters (for example from a setup table schema). */
export interface FormFieldConfig {
  name: string;
  label: string;
  kind: FormFieldKind;
  required?: boolean;
  /** Shown but not editable (keys when editing, audit and computed columns). */
  readOnly?: boolean;
  /** Not shown (keys the database generates, on create). */
  hidden?: boolean;
  maxLength?: number | null;
  min?: number | null;
  max?: number | null;
  precision?: number | null;
  scale?: number | null;
  minDate?: string | null;
  maxDate?: string | null;
  hint?: string;
  lookup?: LookupSource | null;
  /** Fields that span the whole row (long text). */
  wide?: boolean;
}

export type DynamicFormGroup = FormGroup<Record<string, FormControl<unknown>>>;

/** Required that also rejects whitespace-only text. */
export function requiredValue(control: AbstractControl): ValidationErrors | null {
  const value: unknown = control.value;
  const empty = value === null || value === undefined || (typeof value === 'string' && value.trim() === '');
  return empty ? { required: true } : null;
}

/** Max length of the trimmed text (the API trims before saving). */
export function maxTrimmedLength(max: number): ValidatorFn {
  return (control) => {
    const value: unknown = control.value;
    return typeof value === 'string' && value.trim().length > max ? { maxlength: { requiredLength: max, actualLength: value.trim().length } } : null;
  };
}

export function numberRange(min: number | null | undefined, max: number | null | undefined): ValidatorFn {
  return (control) => {
    const value: unknown = control.value;
    if (value === null || value === undefined || value === '') return null;
    const number = Number(value);
    if (!Number.isFinite(number)) return { number: true };
    if ((min !== null && min !== undefined && number < min) || (max !== null && max !== undefined && number > max)) {
      return { range: { min, max } };
    }
    return null;
  };
}

export function wholeNumber(control: AbstractControl): ValidationErrors | null {
  const value: unknown = control.value;
  if (value === null || value === undefined || value === '') return null;
  return Number.isInteger(Number(value)) ? null : { integer: true };
}

/** At most precision - scale digits before and scale digits after the decimal point. */
export function decimalPrecision(precision: number, scale: number): ValidatorFn {
  return (control) => {
    const value: unknown = control.value;
    if (value === null || value === undefined || value === '') return null;
    const text = String(Math.abs(Number(value)));
    if (!/^\d+(\.\d+)?$/.test(text)) return null;
    const [integerPart, fraction = ''] = text.split('.');
    const integerDigits = integerPart.replace(/^0+/, '').length;
    return integerDigits > precision - scale || fraction.replace(/0+$/, '').length > scale ? { precision: { precision, scale } } : null;
  };
}

export function dateRange(min: string | null | undefined, max: string | null | undefined): ValidatorFn {
  return (control) => {
    const value = typeof control.value === 'string' ? toIsoDate(control.value) : '';
    if (!value) return null;
    if ((min && value < min) || (max && value > max)) return { dateRange: { min, max } };
    return null;
  };
}

function validatorsFor(field: FormFieldConfig): ValidatorFn[] {
  const validators: ValidatorFn[] = [];
  if (field.required && field.kind !== 'flag' && field.kind !== 'checkbox') validators.push(requiredValue);
  if ((field.kind === 'text' || field.kind === 'textarea') && field.maxLength) validators.push(maxTrimmedLength(field.maxLength));
  if (field.kind === 'integer') validators.push(wholeNumber);
  if (field.kind === 'integer' || field.kind === 'decimal') validators.push(numberRange(field.min, field.max));
  if (field.kind === 'decimal' && field.precision !== null && field.precision !== undefined) {
    validators.push(decimalPrecision(field.precision, field.scale ?? 0));
  }
  if (field.kind === 'date' || field.kind === 'dateTime') validators.push(dateRange(field.minDate, field.maxDate));
  return validators;
}

/** A form group with one control per editable, visible field. Read-only and hidden fields are left out. */
export function buildFormGroup(fields: FormFieldConfig[], values: Record<string, unknown>): DynamicFormGroup {
  const controls: Record<string, FormControl<unknown>> = {};
  for (const field of fields) {
    if (field.readOnly || field.hidden) continue;
    const initial = values[field.name] ?? (field.kind === 'checkbox' ? false : null);
    controls[field.name] = new FormControl<unknown>(initial, { validators: validatorsFor(field) });
  }
  return new FormGroup(controls);
}

/** The message for the first error of a control. */
export function fieldErrorMessage(control: AbstractControl | null, field: FormFieldConfig): string | null {
  if (!control || !control.invalid || !(control.touched || control.dirty)) return null;
  const fromServer = serverError(control);
  if (fromServer) return fromServer;
  const errors = control.errors ?? {};
  if (errors['required']) return `${field.label} is required.`;
  if (errors['maxlength']) return `Use at most ${field.maxLength} characters.`;
  if (errors['integer'] || errors['number']) return 'Enter a whole number.';
  if (errors['range']) return `Enter a value from ${field.min ?? '...'} to ${field.max ?? '...'}.`;
  if (errors['precision']) {
    const scale = field.scale ?? 0;
    return `Use at most ${(field.precision ?? 0) - scale} digits before and ${scale} after the decimal point.`;
  }
  if (errors['dateRange']) return `Use a date from ${field.minDate ?? '...'} to ${field.maxDate ?? '...'}.`;
  return 'This value is not valid.';
}
