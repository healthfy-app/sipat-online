import type { CalendarCompany, CalendarTraining, SipatCalendar } from '@/api';
import { addDays } from '@/access/dates';
import { monthEnd, monthStart, weeksOf } from './months';

/** What a training is on one of its own days: a day with a date (`day`), or one on which it is only open (`open`). */
export type OwnKind = 'day' | 'open';

/** The same, or a day after its last one on which its company is still open (`tail`). */
type DayKind = OwnKind | 'tail';

/** A training and its company, as the calendar draws them. */
export interface Entry {
  training: CalendarTraining;
  company: CalendarCompany;
  /** The last day it counts on: the company's last open day, when the training carries it past its own. */
  until: string;
  /** The titles of the days that have a date, by day. */
  dated: ReadonlyMap<string, string>;
}

/** A training on one of its own days, in the place it has in that week. */
export interface Slice {
  entry: Entry;
  kind: OwnKind;
  /** The training starts on this day, or has its last day on it. */
  starts: boolean; ends: boolean;
  /** Where the day is in the stretch the training has in this week, and how many days that stretch has. */
  at: number; span: number;
}

/**
 * A day of a month: one place for each line the calendar shows (empty where nothing is) and what did not fit. Apart from
 * the lines, `closing` are the trainings whose company has its last open day here, and `stillOpen` counts the companies
 * that are only open on it, their training over: those are not drawn, so the lines are of what happens on the day.
 */
export interface DayCell { day: string; slots: (Slice | null)[]; rest: Slice[]; closing: Entry[]; stillOpen: number }

/** A month: its weeks, Sunday first, with no day where it is of another month. */
export interface MonthSheet { month: string; weeks: (DayCell | null)[][] }

/** The months to draw. Every day has the same number of lines (`rows`), so the months line up with one another. */
export interface Layout { months: MonthSheet[]; rows: number; hasMore: boolean }

/** How many lines a day has: at least `least`, so a quiet month keeps its shape, and never more than `most`. */
export interface Limits { least: number; most: number }

const names = new Intl.Collator('pt-BR', { sensitivity: 'base', numeric: true });

/**
 * The order of the lines: who starts first on top and, among those, who goes on longer. A long training keeps its line
 * from week to week while the short ones come and go under it.
 */
function byRank(one: Entry, other: Entry): number {
  if (one.training.firstDay !== other.training.firstDay) return one.training.firstDay < other.training.firstDay ? -1 : 1;
  if (one.training.lastDay !== other.training.lastDay) return one.training.lastDay > other.training.lastDay ? -1 : 1;
  return names.compare(one.company.name, other.company.name) || (one.training.id < other.training.id ? -1 : 1);
}

/** The trainings of a calendar with their companies, in the order of the lines. Drafts and demonstrations only when asked. */
export function entriesOf(calendar: SipatCalendar, shown: { drafts: boolean; demos: boolean }): Entry[] {
  const companies = new Map(calendar.companies.map(company => [company.id, company]));
  return calendar.trainings.flatMap((training): Entry[] => {
    const company = companies.get(training.companyId);
    if (!company || (!shown.drafts && !training.isOut) || (!shown.demos && company.isDemo)) return [];
    const until = training.companyOpenUntil && training.companyOpenUntil > training.lastDay ? training.companyOpenUntil : training.lastDay;
    return [{ training, company, until, dated: new Map(training.days.map(day => [day.date, day.title])) }];
  }).sort(byRank);
}

/** What an entry is on a day; null on a day it is not on. */
function kindOn(entry: Entry, day: string): DayKind | null {
  if (day < entry.training.firstDay || day > entry.until) return null;
  if (day > entry.training.lastDay) return 'tail';
  return entry.dated.has(day) ? 'day' : 'open';
}

/** The companies of some entries, each once, by name. */
export function companiesOf(entries: Entry[]): CalendarCompany[] {
  return [...new Map(entries.map(entry => [entry.company.id, entry.company])).values()].sort((one, other) => names.compare(one.name, other.name));
}

/**
 * The days a company is still open after its training is over, on the training that carries that term; null when there
 * are none (no term, or it ends with the training).
 */
export function tailOf(entry: Entry): { from: string; to: string } | null {
  return entry.until > entry.training.lastDay ? { from: addDays(entry.training.lastDay, 1), to: entry.until } : null;
}

const isOwnDay = (entry: Entry, day: string | null): boolean => day !== null && day >= entry.training.firstDay && day <= entry.training.lastDay;

interface Placed { entry: Entry; from: number; to: number; line: number }

/** Each training of a week on the first line where its days are free, in the order given. */
function placeWeek(days: (string | null)[], entries: Entry[]): Placed[] {
  const taken: boolean[][] = [];
  const placed: Placed[] = [];
  for (const entry of entries) {
    const on = days.map(day => isOwnDay(entry, day));
    const from = on.indexOf(true);
    if (from < 0) continue;
    const to = on.lastIndexOf(true);
    let line = 0;
    while (taken[line]?.slice(from, to + 1).some(Boolean)) line++;
    taken[line] ??= Array.from({ length: 7 }, () => false);
    for (let index = from; index <= to; index++) taken[line][index] = true;
    placed.push({ entry, from, to, line });
  }
  return placed;
}

function sliceOf(item: Placed, day: string, index: number): Slice {
  const { training } = item.entry;
  return {
    entry: item.entry,
    kind: item.entry.dated.has(day) ? 'day' : 'open',
    starts: day === training.firstDay,
    ends: day === training.lastDay,
    at: index - item.from,
    span: item.to - item.from + 1,
  };
}

function cellOf(day: string, index: number, placed: Placed[], rows: number, entries: Entry[]): DayCell {
  const here = placed.filter(item => item.from <= index && index <= item.to).sort((one, other) => one.line - other.line);
  return {
    day,
    slots: Array.from({ length: rows }, (_, line) => {
      const item = here.find(one => one.line === line);
      return item ? sliceOf(item, day, index) : null;
    }),
    rest: here.filter(item => item.line >= rows).map(item => sliceOf(item, day, index)),
    closing: entries.filter(entry => entry.training.companyOpenUntil === day),
    stillOpen: entries.filter(entry => kindOn(entry, day) === 'tail').length,
  };
}

/** The months as they are drawn: every training on a line of each week it touches, and what is beyond the last line counted. */
export function layoutOf(months: string[], entries: Entry[], limits: Limits): Layout {
  const placed = months.map(month => {
    const inMonth = entries.filter(entry => entry.training.firstDay <= monthEnd(month) && entry.until >= monthStart(month));
    return { month, inMonth, weeks: weeksOf(month).map(days => ({ days, placed: placeWeek(days, inMonth) })) };
  });
  const lines = placed.flatMap(sheet => sheet.weeks.flatMap(week => week.placed.map(item => item.line + 1)));
  const rows = Math.min(limits.most, lines.reduce((most, line) => Math.max(most, line), limits.least));
  const sheets = placed.map(sheet => ({
    month: sheet.month,
    weeks: sheet.weeks.map(week => week.days.map((day, index) => (day === null ? null : cellOf(day, index, week.placed, rows, sheet.inMonth)))),
  }));
  return { months: sheets, rows, hasMore: sheets.some(sheet => sheet.weeks.some(week => week.some(cell => cell !== null && cell.rest.length > 0))) };
}

/**
 * What is on a day, in the order of the lines: the trainings that have it among their own days (`own`), and those that
 * are over while their company is still open on it (`stillOpen`).
 */
export interface DayOf { own: { entry: Entry; kind: OwnKind }[]; stillOpen: Entry[] }

export function onDay(entries: Entry[], day: string): DayOf {
  const found: DayOf = { own: [], stillOpen: [] };
  for (const entry of entries) {
    const kind = kindOn(entry, day);
    if (kind === 'tail') found.stillOpen.push(entry);
    else if (kind) found.own.push({ entry, kind });
  }
  return found;
}

/** The calendar in numbers: `openToday` counts the trainings people can take today. */
export interface Tally { companies: number; trainings: number; openToday: number }

export function tallyOf(entries: Entry[], today: string): Tally {
  return {
    companies: new Set(entries.map(entry => entry.company.id)).size,
    trainings: entries.length,
    openToday: entries.filter(entry => entry.training.isOut && today >= entry.training.firstDay && today <= entry.training.lastDay).length,
  };
}
