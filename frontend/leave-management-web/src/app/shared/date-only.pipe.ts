import { formatDate } from '@angular/common';
import { LOCALE_ID, Pipe, PipeTransform, inject } from '@angular/core';
import { fromDateOnly } from './date-only';

// Like the date pipe, but for "yyyy-MM-dd" strings: new Date("2027-01-05") would be UTC midnight.
@Pipe({ name: 'dateOnly' })
export class DateOnlyPipe implements PipeTransform {
  private readonly locale = inject(LOCALE_ID);

  transform(value: string): string {
    return formatDate(fromDateOnly(value), 'mediumDate', this.locale);
  }
}
