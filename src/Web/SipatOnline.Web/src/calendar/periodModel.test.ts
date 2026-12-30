import { describe, expect, it } from 'vitest';
import type { CalendarPeriod } from '@/api';
import { calendarCompany as company, calendarPeriods, calendarTraining as training } from '@/test/calendarSample';
import { dayIn, heldIn, linesOver, monthBarsOf, monthLinesOf, periodOf, untilOf, weekPiecesOf, writtenOnAPhone } from './periodModel';
import { weeksOf } from './months';

const period = (id: string, first: string, last: string, held: string[] = []): CalendarPeriod => ({
  company: company(id), trainings: 1, isOut: true, held, stretches: [{ first, last }],
});
const week = ['2026-12-14', '2026-12-15', '2026-12-16', '2026-12-17', '2026-12-18'];

describe('a period in a month', () => {
  it('is cut to the month, and says which of its ends are of the month', () => {
    const open = { held: week, stretches: [{ first: '2026-12-14', last: '2027-01-31' }] };
    expect(monthBarsOf(open, '2026-12')).toEqual([{ from: 14, to: 31, starts: true, ends: false, held: [14, 15, 16, 17, 18] }]);
    expect(monthBarsOf(open, '2027-01')).toEqual([{ from: 1, to: 31, starts: false, ends: true, held: [] }]);
    expect(monthBarsOf(open, '2027-02')).toEqual([]);
    expect(untilOf(open, '2026-12')).toEqual({ day: '2027-01-31', later: true });
    expect(untilOf(open, '2027-01')).toEqual({ day: '2027-01-31', later: false });
    expect(heldIn(open, '2026-12')).toEqual({ first: '2026-12-14', last: '2026-12-18' });
    expect(heldIn(open, '2027-01')).toBeNull();
  });

  it('has a bar for each stretch, each with its own days of training', () => {
    const twice = { held: ['2026-12-01', '2026-12-21'], stretches: [{ first: '2026-12-01', last: '2026-12-05' }, { first: '2026-12-21', last: '2026-12-23' }] };
    expect(monthBarsOf(twice, '2026-12').map(bar => [bar.from, bar.to, bar.held])).toEqual([[1, 5, [1]], [21, 23, [21]]]);
  });

  it('of a training goes to the last day it can be taken on, or to the day its company closes', () => {
    expect(periodOf(training('a', 'x', '2026-12-07', '2026-12-18')).stretches).toEqual([{ first: '2026-12-07', last: '2026-12-18' }]);
    expect(periodOf(training('a', 'x', '2026-12-07', '2026-12-18', { companyOpenUntil: '2027-01-06' })).stretches).toEqual([{ first: '2026-12-07', last: '2027-01-06' }]);
  });

  it('writes on a phone one day a week, the first of the month among them, and today with room around it', () => {
    const written = (today: number) => Array.from({ length: 31 }, (_, place) => place).filter(place => writtenOnAPhone(place, today)).map(place => place + 1);
    // today is of another month: the first day is written as the others are
    expect(written(-1)).toEqual([1, 8, 15, 22, 29]);
    expect(written(1)).toEqual([2, 8, 15, 22, 29]);
    expect(written(29)).toEqual([1, 8, 15, 22, 30]);
  });

  it('writes a day with its year only when the year is another', () => {
    expect([dayIn('2026-12-11', '2026-12'), dayIn('2027-01-31', '2026-12')]).toEqual(['11/12', '31/01/2027']);
  });
});

describe('the lines of a month', () => {
  it('keep a lane each while they are at the same time, and take the one that is free again', () => {
    const month = monthLinesOf([
      period('a', '2026-12-07', '2026-12-11'), period('b', '2026-12-07', '2026-12-11'),
      period('c', '2026-12-14', '2026-12-18'), period('d', '2026-12-14', '2027-01-31'), period('e', '2026-12-14', '2026-12-31'),
    ], '2026-12');
    expect(month?.lines.map(line => [line.period.company.id, line.lane])).toEqual([['a', 0], ['b', 1], ['c', 0], ['d', 1], ['e', 2]]);
    expect(month?.lanes).toBe(3);
    // each company has a colour of its own
    expect(new Set(month?.lines.map(line => line.hue)).size).toBe(5);
  });

  it('give a company the same colour whoever else is in the month', () => {
    const alone = monthLinesOf([period('aurora', '2026-12-07', '2026-12-11')], '2026-12');
    const together = monthLinesOf([period('aurora', '2026-12-07', '2026-12-11'), period('zenite', '2026-12-08', '2026-12-09')], '2026-12');
    expect(together?.lines[0].hue).toBe(alone?.lines[0].hue);
  });

  it('do not fit with more companies than colours, and have a lane for each one that is there at the same time', () => {
    const many = Array.from({ length: 6 }, (_, index) => period(`c${index}`, `2026-12-0${index + 1}`, `2026-12-0${index + 1}`));
    expect(monthLinesOf(many, '2026-12')).toBeNull();
    const together = Array.from({ length: 5 }, (_, index) => period(`c${index}`, '2026-12-07', '2026-12-11'));
    expect(monthLinesOf(together, '2026-12')?.lanes).toBe(5);
  });

  it('are drawn week by week, cut where the week ends and with the days of training in runs', () => {
    const [bar] = monthBarsOf({ held: ['2026-12-03', '2026-12-04', '2026-12-07'], stretches: [{ first: '2026-12-03', last: '2026-12-08' }] }, '2026-12');
    const [first, second, third] = weeksOf('2026-12');
    // December 2026 starts on a Tuesday: the 3rd is a Thursday, the fifth place of its week
    expect(weekPiecesOf([bar], first)).toEqual([{ from: 4, to: 6, starts: true, ends: false, held: [{ from: 4, to: 5 }] }]);
    expect(weekPiecesOf([bar], second)).toEqual([{ from: 0, to: 2, starts: false, ends: true, held: [{ from: 1, to: 1 }] }]);
    expect(weekPiecesOf([bar], third)).toEqual([]);
  });
});

describe('what a month draws over its weeks', () => {
  const two = [period('a', '2026-12-07', '2026-12-11'), period('b', '2026-12-14', '2026-12-18')];
  const read = (over: Partial<Parameters<typeof linesOver>[2]> = {}) => ({ periods: calendarPeriods('2026-12', two), searched: '', failed: false, ...over });

  it('is the lines of its companies when every one of them came, and they fit', () => {
    expect(linesOver('2026-12', 2, read())?.lines.map(line => line.period.company.id)).toEqual(['a', 'b']);
    // nobody in training, and a company still open in the month: its line is there
    expect(linesOver('2026-12', 0, read())?.lanes).toBe(1);
  });

  it('is its numbers with more companies than lines to tell apart, or when the lines did not come', () => {
    expect(linesOver('2026-12', 6, read())).toBeNull();
    expect(linesOver('2026-12', 2, read({ failed: true }))).toBeNull();
    // the month has more companies than the page that came: some are only open in it
    expect(linesOver('2026-12', 2, read({ periods: calendarPeriods('2026-12', two, { total: 40 }) }))).toBeNull();
  });

  it('is not known while the year has not come, nor from the lines of another month, of a search or of a later page', () => {
    expect(linesOver('2026-12', null, read())).toBeUndefined();
    expect(linesOver('2026-12', 2, read({ periods: null }))).toBeUndefined();
    expect(linesOver('2027-01', 2, read())).toBeUndefined();
    expect(linesOver('2026-12', 2, read({ searched: 'a' }))).toBeUndefined();
    expect(linesOver('2026-12', 2, read({ periods: calendarPeriods('2026-12', two, { offset: 100 }) }))).toBeUndefined();
  });
});
