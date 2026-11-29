import { AbstractControl, FormGroup } from '@angular/forms';
import { ApiError } from './api-error';

/**
 * Puts the API's field errors on the matching controls (`{ server: message }`).
 * Returns true when at least one field took an error.
 */
export function applyServerErrors(form: FormGroup, error: ApiError): boolean {
  let applied = false;
  for (const [field, message] of Object.entries(error.fieldErrors)) {
    const control = form.get(field);
    if (!control) continue;
    control.setErrors({ ...control.errors, server: message });
    control.markAsTouched();
    applied = true;
  }
  return applied;
}

/** First message to show under a field (client-side rules first, then the API's). */
export function fieldMessage(
  control: AbstractControl | null,
  messages: Record<string, string>,
): string {
  if (!control?.errors) return '';
  for (const key of Object.keys(control.errors)) {
    if (key === 'server') continue;
    if (messages[key]) return messages[key];
  }
  return control.errors['server'] ?? '';
}
