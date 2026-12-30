import { describe, expect, it } from 'vitest';
import { askOf, paramsOf } from './calendarView';

const read = (query: string) => askOf(new URLSearchParams(query));

describe('the address of the calendar', () => {
  it('says the month, the day, the company and the way to see it, and comes back the same', () => {
    const query = 'mes=2026-12&dia=2026-12-07&empresa=aurora&ver=lista';
    expect(read(query)).toEqual({ month: '2026-12', day: '2026-12-07', company: 'aurora', view: 'list' });
    expect(new URLSearchParams(paramsOf(read(query))).toString()).toBe(query);
    expect(read('ver=mes').view).toBe('month');
  });

  it('is the timeline of the current month when it says nothing, or something that is not a date', () => {
    const plain = { month: null, day: null, company: null, view: 'timeline' };
    expect(read('')).toEqual(plain);
    expect(read('mes=2026-13&dia=2026-02-30&meses=12&ver=ano')).toEqual(plain);
    expect(paramsOf({ ...plain, view: 'timeline' })).toEqual({});
  });

  it('opens a day beside the month, also in an address of before the timeline, and keeps no day in the timeline', () => {
    expect(read('dia=2026-12-07').view).toBe('month');
    // the month of a day is said by the day: a link made in December still opens December in January
    expect([read('dia=2026-12-07').month, read('mes=2027-01&dia=2026-12-07').month]).toEqual(['2026-12', '2027-01']);
    expect(paramsOf({ month: null, day: '2026-12-07', company: null, view: 'month' })).toEqual({ dia: '2026-12-07', ver: 'mes' });
    expect(paramsOf({ month: null, day: '2026-12-07', company: null, view: 'timeline' })).toEqual({});
  });
});
