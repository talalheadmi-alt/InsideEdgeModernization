import { AbstractControl, FormGroup } from '@angular/forms';
import { ApiProblem } from '../../core/http/api-problem';

/** Error key used for messages that came from the API. Cleared by the next edit of the field. */
export const SERVER_ERROR_KEY = 'server';

/**
 * Puts the API's validation messages on the matching form controls.
 * Returns the messages that belong to no control (the "" key and unknown fields), for a form-level alert.
 */
export function applyProblemToForm(
  form: FormGroup,
  problem: ApiProblem,
  fieldMap: Readonly<Record<string, string>> = {},
): string[] {
  const unmatched: string[] = [];
  for (const [field, messages] of Object.entries(problem.errors ?? {})) {
    if (!messages.length) continue;
    const name = fieldMap[field] ?? field;
    const control = name ? form.get(name) : null;
    if (control) {
      control.setErrors({ ...(control.errors ?? {}), [SERVER_ERROR_KEY]: messages[0] });
      control.markAsTouched();
    } else {
      unmatched.push(...messages);
    }
  }
  return unmatched;
}

/** The API message stored on a control by applyProblemToForm, if any. */
export function serverError(control: AbstractControl | null): string | null {
  const value: unknown = control?.errors?.[SERVER_ERROR_KEY];
  return typeof value === 'string' ? value : null;
}
