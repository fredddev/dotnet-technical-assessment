import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup } from '@angular/forms';
import { applyFieldErrors, toApiError } from './problem-details';

const httpError = (status: number, error: unknown = null) => new HttpErrorResponse({ status, error });

describe('toApiError', () => {
  it('should map validation errors to camelCase fields', () => {
    const result = toApiError(
      httpError(400, { title: 'One or more validation errors occurred.', errors: { Email: ['Email is invalid.'] } }),
    );

    expect(result.fieldErrors).toEqual({ email: ['Email is invalid.'] });
    expect(result.message).toBe('Please correct the highlighted fields.');
  });

  it('should use the detail of a business rule error', () => {
    const result = toApiError(httpError(422, { title: 'Unprocessable Entity', detail: 'The request overlaps.' }));

    expect(result).toEqual({ message: 'The request overlaps.', fieldErrors: {} });
  });

  it('should explain when the server cannot be reached', () => {
    expect(toApiError(httpError(0)).message).toBe('Cannot reach the server. Please try again.');
  });

  it('should hide the details of a server error', () => {
    expect(toApiError(httpError(500, { detail: 'boom' })).message).toBe('Something went wrong. Please try again.');
  });
});

describe('applyFieldErrors', () => {
  it('should set the server message on the matching control', () => {
    const form = new FormGroup({ email: new FormControl('') });

    applyFieldErrors(form, { email: ['Email is invalid.'], unknown: ['Ignored.'] });

    expect(form.controls.email.getError('server')).toBe('Email is invalid.');
    expect(form.controls.email.touched).toBe(true);
  });
});
