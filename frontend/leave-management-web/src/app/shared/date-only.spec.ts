import { fromDateOnly, toDateOnly } from './date-only';

describe('date-only', () => {
  it('should format a local date as yyyy-MM-dd', () => {
    expect(toDateOnly(new Date(2027, 0, 5))).toBe('2027-01-05');
  });

  it('should keep the local day late at night', () => {
    // toISOString() would turn this into the next day in time zones west of UTC.
    expect(toDateOnly(new Date(2027, 11, 31, 23, 30))).toBe('2027-12-31');
  });

  it('should parse yyyy-MM-dd as a local date', () => {
    const date = fromDateOnly('2027-01-05');

    expect([date.getFullYear(), date.getMonth(), date.getDate()]).toEqual([2027, 0, 5]);
  });
});
