import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

export const PASSWORD_MIN_LENGTH = 8;
export const PASSWORD_MAX_LENGTH = 30;

export interface PasswordRuleState {
  lengthOk: boolean;
  hasDigit: boolean;
  hasUpper: boolean;
  hasLower: boolean;
  hasSpecial: boolean;
  /** How many of the four character kinds are present. */
  kinds: number;
  satisfied: boolean;
}

/** Same rule as the API (PasswordComplexityPolicy): 8-30 characters and three of digit, upper, lower, special. */
export function evaluatePassword(value: string | null | undefined): PasswordRuleState {
  const password = (value ?? '').trim();
  const hasDigit = /[0-9]/.test(password);
  const hasUpper = /[A-Z]/.test(password);
  const hasLower = /[a-z]/.test(password);
  const hasSpecial = /[^A-Za-z0-9]/.test(password);
  const kinds = [hasDigit, hasUpper, hasLower, hasSpecial].filter(Boolean).length;
  const lengthOk = password.length >= PASSWORD_MIN_LENGTH && password.length <= PASSWORD_MAX_LENGTH;
  return { lengthOk, hasDigit, hasUpper, hasLower, hasSpecial, kinds, satisfied: lengthOk && kinds >= 3 };
}

/** Control validator: `{ passwordRules: true }` when the password breaks the complexity rule. */
export function passwordRulesValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = typeof control.value === 'string' ? control.value : '';
    if (!value) return null;
    return evaluatePassword(value).satisfied ? null : { passwordRules: true };
  };
}

/** Group validator: `{ mismatch: true }` when the two fields differ. */
export function matchingFieldsValidator(field: string, confirmField: string): ValidatorFn {
  return (group: AbstractControl): ValidationErrors | null => {
    const value = group.get(field)?.value;
    const confirm = group.get(confirmField)?.value;
    if (!confirm) return null;
    return value === confirm ? null : { mismatch: true };
  };
}
