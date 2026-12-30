import type { CalendarChoice, CalendarCompany, CalendarCompanyDetail, CalendarDayDetail, CalendarTraining, CalendarYear, SipatCalendar } from '@/api';
import { monthOf, monthsFrom, monthStart } from './months';
import { lastOnCalendar } from './periodModel';

/** A training and its company, as a line of the list. */
export interface Entry { training: CalendarTraining; company: CalendarCompany }

/** The trainings of some months with their companies, in the order the server says them. Drafts and demonstrations only when asked. */
export function entriesOf(calendar: SipatCalendar, shown: CalendarChoice): Entry[] {
  const companies = new Map(calendar.companies.map(company => [company.id, company]));
  return calendar.trainings.flatMap((training): Entry[] => {
    const company = companies.get(training.companyId);
    return !company || (!shown.drafts && !training.isOut) || (!shown.demos && company.isDemo) ? [] : [{ training, company }];
  });
}

/** How full a day is, from 0 (nobody) to 4. */
export type Tone = 0 | 1 | 2 | 3 | 4;

/**
 * The tone of a day beside the fullest day of its year, so a colour means the same in every month. A year whose days
 * never pass four companies is read as it is, one tone for each: two companies are not a full day because no day has three.
 */
export const toneOf = (companies: number, fullest: number): Tone => Math.ceil(companies / Math.max(fullest, 4) * 4) as Tone;

export const fullestOf = (year: CalendarYear | null): number => (year?.days ?? []).reduce((most, day) => Math.max(most, day.companies), 0);

/** How many companies the year says are in training on a day; null while the year has not come. */
export const companiesOn = (year: CalendarYear | null, day: string): number | null => (year ? year.days.find(one => one.date === day)?.companies ?? 0 : null);

/**
 * What a day is to a company alone on the calendar: one of its training, one on which a training is only open, one on
 * which its trainings are over and the company is still open (`kept`), or none of these.
 */
export interface Mark { kind: 'held' | 'open' | 'kept' | null; closes: boolean }

export function markOf({ company, trainings }: CalendarCompanyDetail, day: string): Mark {
  const held = trainings.some(training => training.heldOn.includes(day));
  const open = trainings.some(training => training.isOut && training.firstDay <= day && day <= training.lastDay);
  // the company stays on the calendar after its trainings, until it closes: its line in the month goes that far too
  const kept = trainings.some(training => training.isOut && training.firstDay <= day && day <= lastOnCalendar(training));
  return { kind: held ? 'held' : open ? 'open' : kept ? 'kept' : null, closes: company.openUntil === day };
}

/** The first of the fullest days of a month; null when nobody is in training in it. */
function fullestDayOf(year: CalendarYear, month: string): string | null {
  const days = year.days.filter(day => monthOf(day.date) === month);
  return days.reduce<(typeof days)[number] | null>((best, day) => (!best || day.companies > best.companies ? day : best), null)?.date ?? null;
}

/**
 * The day told beside a month: the one asked for, else today when it is of the month, else its fullest. Null while that
 * waits for the numbers of the year.
 */
export function dayBeside(month: string, asked: string | null, today: string, year: CalendarYear | null): string | null {
  const known = [asked, today].find(day => day && monthOf(day) === month);
  if (known) return known;
  return year && (fullestDayOf(year, month) ?? monthStart(month));
}

/** The bars of a year for a company alone: 1 in the months it has training, 0 in the others. */
export function barsOf(trainings: CalendarTraining[], year: string): number[] {
  const held = new Set(trainings.flatMap(training => training.heldOn.map(monthOf)));
  return monthsFrom(`${year}-01`, 12).map(month => (held.has(month) ? 1 : 0));
}

/** The first day with training after this one, in the same year; the server says the days in order. */
export const nextDayOf = (year: CalendarYear, day: string): string | null => year.days.find(one => one.date > day)?.date ?? null;

/** The last day with training before this one, in the same year. */
export const earlierDayOf = (year: CalendarYear, day: string): string | null => year.days.filter(one => one.date < day).at(-1)?.date ?? null;

/** The day of a company to go to when it is chosen: the next one it has or, when all went by, its last. */
export function dayToShow(trainings: CalendarTraining[], today: string): string | null {
  const days = trainings.flatMap(training => training.heldOn).sort();
  return days.find(day => day >= today) ?? days.at(-1) ?? null;
}

/** Where a company is in its training on a day. */
export type Stage = 'starts' | 'ends' | 'middle';

/** A company on a day: its trainings held on it, where it is in them, and the last day of theirs. */
export interface Presence { company: CalendarCompany; trainings: CalendarTraining[]; stage: Stage; last: string }

/** The companies of a day, each once however many trainings it has on it, in the order the server says them. */
export function presencesOf({ day, companies, trainings }: CalendarDayDetail): Presence[] {
  return companies.map(company => {
    const own = trainings.filter(training => training.companyId === company.id);
    const last = own.map(training => training.heldOn.at(-1) ?? day).sort().at(-1) ?? day;
    const starts = own.some(training => training.heldOn[0] === day);
    return { company, trainings: own, last, stage: starts ? 'starts' : last === day ? 'ends' : 'middle' };
  });
}
