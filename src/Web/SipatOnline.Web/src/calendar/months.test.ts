import { describe, expect, it } from 'vitest';
import { addMonths, isMonth, monthEnd, monthOf, monthsFrom, monthStart, sameDayIn, weekdayOf, weeksOf } from './months';

describe('a month of the calendar', () => {
  it.each(['2026-12', '2020-01', '2100-12'])('takes %s', text => expect(isMonth(text)).toBe(true));

  it.each([null, '', '2026-13', '2026-00', '2026-1', '26-12', '2019-12', '2101-01', '2026-12-01', 'dezembro'])(
    'refuses %s, which is whatever somebody typed in the address', text => expect(isMonth(text)).toBe(false));

  it('goes forward and back across the years', () => {
    expect(addMonths('2026-12', 1)).toBe('2027-01');
    expect(addMonths('2027-01', -1)).toBe('2026-12');
    expect(addMonths('2026-03', 12)).toBe('2027-03');
    expect(monthsFrom('2026-11', 3)).toEqual(['2026-11', '2026-12', '2027-01']);
  });

  it('stays inside the years the server takes', () => {
    expect(addMonths('2020-01', -1)).toBe('2020-01');
    expect(addMonths('2100-12', 5)).toBe('2100-12');
  });

  it('knows its first and its last day, in a leap year too', () => {
    expect([monthStart('2027-02'), monthEnd('2027-02')]).toEqual(['2027-02-01', '2027-02-28']);
    expect(monthEnd('2028-02')).toBe('2028-02-29');
    expect(monthEnd('2026-12')).toBe('2026-12-31');
    expect(monthOf('2026-12-31')).toBe('2026-12');
  });
});

describe('the weeks of a month', () => {
  it('start on Sunday, with an empty place where the day is of another month', () => {
    const weeks = weeksOf('2026-12');
    expect(weekdayOf('2026-12-01')).toBe(2);
    expect(weeks).toHaveLength(5);
    expect(weeks[0]).toEqual([null, null, '2026-12-01', '2026-12-02', '2026-12-03', '2026-12-04', '2026-12-05']);
    expect(weeks[4]).toEqual(['2026-12-27', '2026-12-28', '2026-12-29', '2026-12-30', '2026-12-31', null, null]);
  });

  it('are six when the month starts late in the week, and four in a February that starts on a Sunday', () => {
    expect(weeksOf('2027-01')).toHaveLength(6);
    expect(weeksOf('2026-02')).toHaveLength(4);
    expect(weeksOf('2027-01').every(week => week.length === 7)).toBe(true);
  });
});

describe('the same day in another month', () => {
  it('is the last day where that month is shorter', () => {
    expect(sameDayIn('2026-12-15', 1)).toBe('2027-01-15');
    expect(sameDayIn('2027-01-31', 1)).toBe('2027-02-28');
    expect(sameDayIn('2027-03-31', -1)).toBe('2027-02-28');
    expect(sameDayIn('2028-02-29', 12)).toBe('2029-02-28');
  });
});
