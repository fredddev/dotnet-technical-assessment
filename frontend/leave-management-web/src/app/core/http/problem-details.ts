import { HttpErrorResponse } from '@angular/common/http';
import { FormGroup } from '@angular/forms';

export interface ApiError {
  message: string;
  fieldErrors: Record<string, string[]>;
}

// Shape of the RFC 9457 responses produced by ProblemDetailsExceptionHandler.
interface ProblemDetails {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

const GENERIC_MESSAGE = 'Something went wrong. Please try again.';

export function toApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse) || error.status >= 500) {
    return { message: GENERIC_MESSAGE, fieldErrors: {} };
  }
  if (error.status === 0) {
    return { message: 'Cannot reach the server. Please try again.', fieldErrors: {} };
  }

  const problem = (error.error ?? {}) as ProblemDetails;
  const fieldErrors: Record<string, string[]> = {};
  for (const [field, messages] of Object.entries(problem.errors ?? {})) {
    fieldErrors[toCamelCase(field)] = messages;
  }

  const message =
    Object.keys(fieldErrors).length > 0
      ? 'Please correct the highlighted fields.'
      : (problem.detail ?? problem.title ?? GENERIC_MESSAGE);

  return { message, fieldErrors };
}

export function applyFieldErrors(form: FormGroup, fieldErrors: Record<string, string[]>): void {
  for (const [field, messages] of Object.entries(fieldErrors)) {
    const control = form.get(field);
    if (control && messages.length > 0) {
      control.setErrors({ server: messages[0] });
      control.markAsTouched();
    }
  }
}

// FluentValidation reports "StartDate"; the form control is "startDate".
const toCamelCase = (field: string) => field.charAt(0).toLowerCase() + field.slice(1);
