import { FormGroup } from '@angular/forms';

export interface ApiError {
  message: string;
  fieldErrors: Record<string, string[]>;
}

export function toApiError(_error: unknown): ApiError {
  throw new Error('Not implemented');
}

export function applyFieldErrors(_form: FormGroup, _fieldErrors: Record<string, string[]>): void {
  throw new Error('Not implemented');
}
