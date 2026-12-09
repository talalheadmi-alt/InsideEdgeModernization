import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/** Legacy CommonUtility.isEmail (the API checks the same expression). */
export const LEGACY_EMAIL = /^([a-zA-Z0-9_\-.]+)@((\[[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\.)|(([a-zA-Z0-9-]+\.)+))([a-zA-Z]{2,4}|[0-9]{1,3})(\]?)$/;

/** The first non-blank address of a separated list that is not an e-mail address, or null. */
export function invalidEmailIn(value: string | null | undefined, separator: string): string | null {
  for (const address of (value ?? '').split(separator).map((a) => a.trim())) {
    if (address && !LEGACY_EMAIL.test(address)) return address;
  }
  return null;
}

/** Validator: every non-blank address of the separated list is an e-mail address. The error holds the bad address. */
export function legacyEmailListValidator(separator: string): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const bad = invalidEmailIn(control.value as string, separator);
    return bad ? { email: bad } : null;
  };
}
