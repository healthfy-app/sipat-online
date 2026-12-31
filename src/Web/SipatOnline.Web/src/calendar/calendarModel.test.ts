import { describe, expect, it } from 'vitest';
import { calendarCompany as company, calendarTraining as training, calendarYear, sipatCalendar } from '@/test/calendarSample';
import { dayBeside, dayToShow, entriesOf, markOf, nextDayOf, presencesOf, toneOf } from './calendarModel';

const week = ['2026-12-07', '2026-12-08', '2026-12-09'];

describe('the calendar in numbers', () => {
  it('has a tone for each company while the days are quiet, and shares the four when they are full', () => {
    expect([0, 1, 2, 3].map(count => toneOf(count, 3))).toEqual([0, 1, 2, 3]);
    expect([0, 1, 40, 41, 160].map(count => toneOf(count, 160))).toEqual([0, 1, 1, 2, 4]);
  });

  it('opens a month on the first of its fullest days, and knows the next day with training', () => {
    const year = calendarYear({ '2026-11-30': 9, '2026-12-07': 1, '2026-12-08': 3, '2026-12-09': 3 });
    expect(dayBeside('2026-12', null, '2026-11-02', year)).toBe('2026-12-08');
    expect(dayBeside('2026-12', null, '2026-12-28', year)).toBe('2026-12-28');
    expect(dayBeside('2026-12', '2026-12-03', '2026-12-28', year)).toBe('2026-12-03');
    expect(dayBeside('2026-10', null, '2026-12-28', year)).toBe('2026-10-01');
    expect(dayBeside('2026-10', null, '2026-12-28', null)).toBeNull();
    expect(nextDayOf(year, '2026-12-01')).toBe('2026-12-07');
    expect(nextDayOf(year, '2026-12-09')).toBeNull();
  });
});

describe('the companies of a day', () => {
  it('come once each, with where they are in their training and until when', () => {
    const detail = {
      day: '2026-12-08', onlyOpen: [],
      companies: [company('a'), company('b'), company('c')],
      trainings: [
        training('one', 'a', week[0], week[2], { heldOn: week }), training('two', 'a', week[0], week[1], { heldOn: week.slice(0, 2) }),
        training('new', 'b', week[1], week[1], { heldOn: [week[1]] }), training('over', 'c', week[0], week[1], { heldOn: week.slice(0, 2) }),
      ],
    };
    expect(presencesOf(detail).map(one => [one.company.id, one.trainings.length, one.stage, one.last])).toEqual([
      ['a', 2, 'middle', week[2]], ['b', 1, 'starts', week[1]], ['c', 1, 'ends', week[1]],
    ]);
  });
});

describe('a company alone on the calendar', () => {
  const detail = { company: company('a', { openUntil: '2026-12-20' }), trainings: [training('one', 'a', week[0], '2026-12-15', { heldOn: week })] };

  it('has the days of its training, the ones it is only open, and the one it closes on', () => {
    expect(markOf(detail, week[1])).toEqual({ kind: 'held', closes: false });
    expect(markOf(detail, '2026-12-12')).toEqual({ kind: 'open', closes: false });
    expect(markOf(detail, '2026-12-20')).toEqual({ kind: null, closes: true });
  });

  it('stays on the calendar after its trainings, until the day it closes, when the last one carries that day', () => {
    const carried = { ...detail, trainings: [training('one', 'a', week[0], '2026-12-15', { heldOn: week, companyOpenUntil: '2026-12-20' })] };
    expect(markOf(carried, '2026-12-15')).toEqual({ kind: 'open', closes: false });
    expect(markOf(carried, '2026-12-18')).toEqual({ kind: 'kept', closes: false });
    expect(markOf(carried, '2026-12-20')).toEqual({ kind: 'kept', closes: true });
    expect(markOf(carried, '2026-12-21')).toEqual({ kind: null, closes: false });
  });

  it('goes to the next day it has or, when all went by, to its last', () => {
    expect(dayToShow(detail.trainings, '2026-12-08')).toBe('2026-12-08');
    expect(dayToShow(detail.trainings, '2027-01-01')).toBe('2026-12-09');
    expect(dayToShow([], '2027-01-01')).toBeNull();
  });
});

it('the list leaves out the drafts and the demonstrations that were not asked for', () => {
  const calendar = sipatCalendar([company('a'), company('demo', { isDemo: true })], [
    training('out', 'a', week[0], week[1]), training('draft', 'a', week[0], week[1], { isOut: false }), training('shown', 'demo', week[0], week[1]),
  ]);
  expect(entriesOf(calendar, { drafts: false, demos: false }).map(entry => entry.training.id)).toEqual(['out']);
  expect(entriesOf(calendar, { drafts: true, demos: true })).toHaveLength(3);
});
