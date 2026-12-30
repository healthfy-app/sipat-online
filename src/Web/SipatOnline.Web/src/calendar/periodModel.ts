import type { CalendarPeriod, CalendarPeriods, CalendarStretch, CalendarTraining } from '@/api';
import { dayLabel } from '@/access/dates';
import { shortDay } from './calendarWords';
import { monthEnd, monthOf, monthStart } from './months';

/*
 * The time a company is on the calendar, as it is drawn in a month: a line with the days of training strong, and the days
 * it is only open, light. A day of the month is said by its number here, 1 the first, which is also its column.
 */

/** What a line is drawn from: the days of training, and the stretches it is on the calendar for, whole. */
export interface Period { held: string[]; stretches: CalendarStretch[] }

/** A stretch inside a month. An end that is of another month is drawn cut, so the line is seen to go on. */
export interface MonthBar {
  from: number; to: number;
  /** It starts in the month; it ends in it. */
  starts: boolean; ends: boolean;
  /** The days of training in it. */
  held: number[];
}

const numberOf = (day: string): number => Number(day.slice(8, 10));

/** What a period has in a month: its stretches cut to it, each with its days of training. */
export function monthBarsOf(period: Period, month: string): MonthBar[] {
  const [start, end] = [monthStart(month), monthEnd(month)];
  return period.stretches.filter(stretch => stretch.first <= end && stretch.last >= start).map(stretch => ({
    from: stretch.first < start ? 1 : numberOf(stretch.first),
    to: stretch.last > end ? numberOf(end) : numberOf(stretch.last),
    starts: stretch.first >= start,
    ends: stretch.last <= end,
    held: period.held.filter(day => day >= start && day <= end && day >= stretch.first && day <= stretch.last).map(numberOf),
  }));
}

/** A training as a period: from its first day to the last it can be taken on, or to the day its company closes. */
export const periodOf = (training: CalendarTraining): Period => ({
  held: training.heldOn,
  stretches: [{ first: training.firstDay, last: training.companyOpenUntil && training.companyOpenUntil > training.lastDay ? training.companyOpenUntil : training.lastDay }],
});

/** Until when a period goes, from what it has in a month: `later` when that day is after the month. */
export function untilOf(period: Period, month: string): { day: string; later: boolean } | null {
  const [start, end] = [monthStart(month), monthEnd(month)];
  const last = period.stretches.filter(stretch => stretch.first <= end && stretch.last >= start).at(-1);
  return last ? { day: last.last, later: last.last > end } : null;
}

/** 11/12, with the year when it is not the one of the month on the screen: 31/01/2027. */
export const dayIn = (day: string, month: string): string => (day.slice(0, 4) === month.slice(0, 4) ? shortDay(day) : dayLabel(day));

/** The days of training of a period in a month, as they are said: one day, or from the first to the last. */
export function heldIn(period: Period, month: string): { first: string; last: string } | null {
  const days = period.held.filter(day => day.slice(0, 7) === month);
  return days.length > 0 ? { first: days[0], last: days[days.length - 1] } : null;
}

/**
 * The colours of the lines of a month, one for each company. Any two of them may be side by side, and these five are the
 * most that are still told apart then, also by who does not see every colour (measured: the least alike are 8,3 apart for
 * who sees no red, 8,8 for who sees no blue, 17,2 with every colour). A sixth company has no colour: the month goes back
 * to its numbers, and the timeline has a line for each.
 */
export const lineHues = ['#00b894', '#f2a600', '#008a17', '#6a4ce2', '#ec4647'];
/** How many companies a month can have a line each. */
export const mostLines = lineHues.length;

/** A company's line in the weeks of a month: the lane it keeps, and which colour is its own. */
export interface MonthLine { period: CalendarPeriod; bars: MonthBar[]; lane: number; hue: number }

/** The lines of a month, and how many lanes they take, one under the other. */
export interface MonthLines { lines: MonthLine[]; lanes: number }

const hashOf = (text: string): number => [...text].reduce((hash, letter) => (hash * 31 + (letter.codePointAt(0) ?? 0)) >>> 0, 0);

/** A colour for each company, the same from month to month whenever it can be: the one its id asks for, or the next free. */
function huesOf(ids: string[]): Map<string, number> {
  const hues = new Map<string, number>();
  const taken = new Set<number>();
  for (const id of [...ids].sort()) {
    let hue = hashOf(id) % mostLines;
    while (taken.has(hue)) hue = (hue + 1) % mostLines;
    taken.add(hue);
    hues.set(id, hue);
  }
  return hues;
}

/**
 * The lines of a month, one for each company, each in the lane it keeps from its first day to its last: two companies
 * share a lane when one has left the calendar before the other comes. Null with more companies than colours. `periods`
 * are every company of the month, in the order they start.
 */
export function monthLinesOf(periods: CalendarPeriod[], month: string): MonthLines | null {
  if (periods.length > mostLines) return null;
  const hues = huesOf(periods.map(period => period.company.id));
  const ends: number[] = [];
  const lines: MonthLine[] = [];
  for (const period of periods) {
    const bars = monthBarsOf(period, month);
    if (bars.length === 0) continue;
    const [first, last] = [bars[0].from, bars[bars.length - 1].to];
    const free = ends.findIndex(end => end < first);
    const lane = free === -1 ? ends.length : free;
    ends[lane] = last;
    lines.push({ period, bars, lane, hue: hues.get(period.company.id) ?? 0 });
  }
  return { lines, lanes: ends.length };
}

/**
 * What a month draws over its weeks, from what is known of it: the lines of its companies, when each has one and they
 * fit; null when they do not, and the month says its numbers; undefined while that is not known, and the days wait with
 * nothing on them, so that numbers never give way to lines.
 *
 * `inTraining` is how many companies the year says are in training in the month: null while the year has not come, and
 * with more of them than there are colours nothing else has to be asked. `periods` is the page of lines on the screen,
 * which may be of another month, of a search or of a later page: then it says nothing of this month whole.
 */
export function linesOver(month: string, inTraining: number | null, { periods, searched, failed }: {
  periods: CalendarPeriods | null; searched: string; failed: boolean;
}): MonthLines | null | undefined {
  if (inTraining === null) return undefined;
  if (inTraining > mostLines || failed) return null;
  if (!periods || searched !== '' || periods.offset > 0 || monthOf(periods.from) !== month) return undefined;
  return periods.total > periods.companies.length ? null : monthLinesOf(periods.companies, month);
}

/** A piece of a line in a week: from which of the seven places to which, and the places with training, as runs. */
export interface WeekPiece { from: number; to: number; starts: boolean; ends: boolean; held: { from: number; to: number }[] }

/** Days in a row made runs: 7, 8, 9 and 11 are 7 to 9, and 11. */
function runsOf(places: number[]): { from: number; to: number }[] {
  const runs: { from: number; to: number }[] = [];
  for (const place of places) {
    const last = runs.at(-1);
    if (last && last.to === place - 1) last.to = place;
    else runs.push({ from: place, to: place });
  }
  return runs;
}

/** What the bars of a line have in a week of the month; `week` are its seven places, empty where the day is of another month. */
export function weekPiecesOf(bars: MonthBar[], week: (string | null)[]): WeekPiece[] {
  const places = week.flatMap((day, place) => (day ? [{ day: numberOf(day), place }] : []));
  if (places.length === 0) return [];
  const [first, last] = [places[0], places[places.length - 1]];
  // the days of a week are in a row: a day is as far from the first as its place is
  const placeOf = (day: number) => first.place + day - first.day;
  return bars.filter(bar => bar.from <= last.day && bar.to >= first.day).map(bar => ({
    from: placeOf(Math.max(bar.from, first.day)),
    to: placeOf(Math.min(bar.to, last.day)),
    starts: bar.starts && bar.from >= first.day,
    ends: bar.ends && bar.to <= last.day,
    held: runsOf(bar.held.filter(day => day >= first.day && day <= last.day).map(placeOf)),
  }));
}
