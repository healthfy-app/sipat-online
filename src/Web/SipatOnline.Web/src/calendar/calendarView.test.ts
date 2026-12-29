import { describe, expect, it } from 'vitest';
import { askOf, paramsOf } from './calendarView';

const read = (query: string) => askOf(new URLSearchParams(query));

describe('the address of the calendar', () => {
  it('says the month, the day, the company and the list, and comes back the same', () => {
    const query = 'mes=2026-12&dia=2026-12-07&empresa=aurora&ver=lista';
    expect(read(query)).toEqual({ month: '2026-12', day: '2026-12-07', company: 'aurora', list: true });
    expect(new URLSearchParams(paramsOf(read(query))).toString()).toBe(query);
  });

  it('is the current month when it says nothing, or something that is not a date', () => {
    const plain = { month: null, day: null, company: null, list: false };
    expect(read('')).toEqual(plain);
    expect(read('mes=2026-13&dia=2026-02-30&meses=12')).toEqual(plain);
    expect(paramsOf(plain)).toEqual({});
  });
});
