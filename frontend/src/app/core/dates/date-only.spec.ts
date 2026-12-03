import { addMonths, toDateOnly } from './date-only';

describe('addMonths', () => {
  it('keeps the day when it exists in the target month', () => {
    expect(toDateOnly(addMonths(new Date(2026, 11, 3), 6))).toBe('2027-06-03');
  });

  it('stops at the last day of a shorter month, like the API', () => {
    expect(toDateOnly(addMonths(new Date(2026, 7, 31), 6))).toBe('2027-02-28');
    expect(toDateOnly(addMonths(new Date(2027, 7, 31), 6))).toBe('2028-02-29');
  });
});
