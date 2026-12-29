import { describe, expect, it } from 'vitest';
import { calendarCompany as company, calendarTraining as training, sipatCalendar } from '@/test/calendarSample';
import { companiesOf, entriesOf, layoutOf, onDay, tailOf, tallyOf, type DayCell, type Layout } from './calendarModel';

const all = { drafts: true, demos: true };
const limits = { least: 3, most: 5 };

/** A day of the months drawn. */
function cell(layout: Layout, day: string): DayCell {
  const found = layout.months.flatMap(sheet => sheet.weeks.flat()).find(one => one?.day === day);
  if (!found) throw new Error(`${day} is not drawn`);
  return found;
}
/** The training on each line of a day; null where the line is empty. */
const lines = (layout: Layout, day: string) => cell(layout, day).slots.map(slice => slice?.entry.training.id ?? null);

describe('the trainings of a calendar', () => {
  const calendar = sipatCalendar(
    [company('a', { name: 'Aurora' }), company('b', { name: 'boreal' }), company('demo', { isDemo: true })],
    [
      training('late', 'a', '2026-12-14', '2026-12-18'),
      training('short', 'b', '2026-12-07', '2026-12-09'),
      training('long', 'a', '2026-12-07', '2026-12-11'),
      training('draft', 'b', '2026-12-07', '2026-12-11', { isOut: false }),
      training('shown', 'demo', '2026-12-01', '2026-12-02'),
      training('orphan', 'gone', '2026-12-01', '2026-12-02'),
    ],
  );

  it('come in the order of the lines: who starts first, then who goes on longer, then the name of the company', () => {
    expect(entriesOf(calendar, all).map(entry => entry.training.id)).toEqual(['shown', 'long', 'draft', 'short', 'late']);
  });

  it('leave out the drafts and the demonstrations that were not asked for', () => {
    expect(entriesOf(calendar, { drafts: false, demos: false }).map(entry => entry.training.id)).toEqual(['long', 'short', 'late']);
  });

  it('count until the last day their company is open, when that is after their own', () => {
    const entries = entriesOf(sipatCalendar([company('a')], [
      training('carried', 'a', '2026-12-07', '2026-12-11', { companyOpenUntil: '2027-01-06' }),
      training('plain', 'a', '2026-12-14', '2026-12-18'),
      training('closed', 'a', '2026-12-21', '2026-12-24', { companyOpenUntil: '2026-12-22' }),
    ]), all);
    expect(entries.map(entry => entry.until)).toEqual(['2027-01-06', '2026-12-18', '2026-12-24']);
  });
});

describe('the lines of a week', () => {
  const companies = [company('a'), company('b'), company('c')];

  it('give each training the first free line, and keep it along its days', () => {
    const layout = layoutOf(['2026-12'], entriesOf(sipatCalendar(companies, [
      training('week', 'a', '2026-12-07', '2026-12-11'),
      training('start', 'b', '2026-12-07', '2026-12-08'),
      training('end', 'c', '2026-12-10', '2026-12-11'),
    ]), all), limits);
    expect(lines(layout, '2026-12-07')).toEqual(['week', 'start', null]);
    expect(lines(layout, '2026-12-09')).toEqual(['week', null, null]);
    // the line the first short one left is free for the second
    expect(lines(layout, '2026-12-10')).toEqual(['week', 'end', null]);
  });

  it('say where a day is in the stretch of its week, when the training crosses the weekend', () => {
    // Thursday to Tuesday: three days at the end of a week and three at the start of the next
    const crossing = training('crossing', 'a', '2026-12-10', '2026-12-15', { days: [{ date: '2026-12-10', title: 'Abertura' }] });
    const layout = layoutOf(['2026-12'], entriesOf(sipatCalendar(companies, [crossing]), all), limits);
    const at = (day: string) => {
      const [slice] = cell(layout, day).slots;
      return slice && { kind: slice.kind, starts: slice.starts, ends: slice.ends, at: slice.at, span: slice.span };
    };
    expect(at('2026-12-10')).toEqual({ kind: 'day', starts: true, ends: false, at: 0, span: 3 });
    expect(at('2026-12-12')).toEqual({ kind: 'open', starts: false, ends: false, at: 2, span: 3 });
    expect(at('2026-12-13')).toEqual({ kind: 'open', starts: false, ends: false, at: 0, span: 3 });
    expect(at('2026-12-15')).toEqual({ kind: 'open', starts: false, ends: true, at: 2, span: 3 });
  });

  it('are as many on every day: a few even in a quiet month, and no more than fit, with the others counted', () => {
    const many = ['a', 'b', 'c', 'd', 'e', 'f', 'g'].map(id => training(id, 'a', '2026-12-07', '2026-12-08'));
    const busy = layoutOf(['2026-12'], entriesOf(sipatCalendar(companies, many), all), limits);
    expect([busy.rows, busy.hasMore]).toEqual([5, true]);
    expect(cell(busy, '2026-12-07').rest.map(slice => slice.entry.training.id)).toEqual(['f', 'g']);
    expect(lines(busy, '2026-12-20')).toEqual([null, null, null, null, null]);

    const quiet = layoutOf(['2026-12'], [], limits);
    expect([quiet.rows, quiet.hasMore]).toEqual([3, false]);
  });

  it('draw a training in every month it crosses, and no day twice', () => {
    const turn = entriesOf(sipatCalendar(companies, [training('turn', 'a', '2026-12-30', '2027-01-02')]), all);
    const layout = layoutOf(['2026-12', '2027-01'], turn, limits);
    expect(lines(layout, '2026-12-31')[0]).toBe('turn');
    expect(lines(layout, '2027-01-01')[0]).toBe('turn');
    const days = layout.months.flatMap(sheet => sheet.weeks.flat()).flatMap(one => (one ? [one.day] : []));
    expect(days).toHaveLength(62);
    expect(new Set(days).size).toBe(62);
  });
});

describe('until when a company is open', () => {
  const entries = entriesOf(sipatCalendar([company('a')], [training('sipat', 'a', '2026-12-07', '2026-12-11', { companyOpenUntil: '2027-01-06' })]), all);
  const layout = layoutOf(['2026-12', '2027-01'], entries, limits);

  it('is not a line: the lines are of the days of the training', () => {
    expect(lines(layout, '2026-12-11')).toEqual(['sipat', null, null]);
    expect(lines(layout, '2026-12-12')).toEqual([null, null, null]);
  });

  it('is counted on each day in between, and marked on the last one', () => {
    expect(cell(layout, '2026-12-11').stillOpen).toBe(0);
    expect(cell(layout, '2026-12-12').stillOpen).toBe(1);
    expect(cell(layout, '2027-01-05').closing).toEqual([]);
    expect(cell(layout, '2027-01-06').closing).toEqual(entries);
    expect(cell(layout, '2027-01-06').stillOpen).toBe(1);
    expect(cell(layout, '2027-01-07').stillOpen).toBe(0);
  });

  it('is the stretch painted for the company in focus, from the day after its training', () => {
    expect(tailOf(entries[0])).toEqual({ from: '2026-12-12', to: '2027-01-06' });
    expect(entriesOf(sipatCalendar([company('a')], [training('plain', 'a', '2026-12-07', '2026-12-11')]), all).map(tailOf)).toEqual([null]);
  });

  it('is told apart from the trainings of a day, when the day is opened', () => {
    expect(onDay(entries, '2026-12-06')).toEqual({ own: [], stillOpen: [] });
    expect(onDay(entries, '2026-12-08')).toEqual({ own: [{ entry: entries[0], kind: 'open' }], stillOpen: [] });
    expect(onDay(entries, '2026-12-20')).toEqual({ own: [], stillOpen: entries });
    expect(onDay(entries, '2027-01-07')).toEqual({ own: [], stillOpen: [] });
  });
});

describe('the calendar in numbers', () => {
  it('counts each company once, and as open today only what people can take today', () => {
    const entries = entriesOf(sipatCalendar([company('a'), company('b')], [
      training('now', 'a', '2026-12-28', '2026-12-30'),
      training('draft', 'a', '2026-12-28', '2026-12-30', { isOut: false }),
      training('over', 'b', '2026-12-07', '2026-12-11', { companyOpenUntil: '2027-01-06' }),
    ]), all);
    expect(tallyOf(entries, '2026-12-28')).toEqual({ companies: 2, trainings: 3, openToday: 1 });
  });

  it('names each company once, in the order of the alphabet whatever the capitals and the accents', () => {
    const entries = entriesOf(sipatCalendar(
      [company('z', { name: 'Zênite' }), company('a', { name: 'água Viva' }), company('b', { name: 'Boreal' })],
      [training('1', 'z', '2026-12-01', '2026-12-02'), training('2', 'a', '2026-12-03', '2026-12-04'), training('3', 'a', '2026-12-07', '2026-12-08'), training('4', 'b', '2026-12-09', '2026-12-10')],
    ), all);
    expect(companiesOf(entries).map(one => one.name)).toEqual(['água Viva', 'Boreal', 'Zênite']);
  });
});
