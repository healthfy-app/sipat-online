import { addDays } from '@/access/dates';

/*
 * The months of the calendar. A month is yyyy-MM and a day yyyy-MM-dd, as the server says them: texts, so no time zone
 * moves them, and comparing the texts compares the days.
 */

/** The years the server takes a month from. */
const firstYear = 2020;
const lastYear = 2100;

/** The month of a day. */
export const monthOf = (day: string): string => day.slice(0, 7);

/** Whether a text is a month the calendar can show: what comes in the address is whatever somebody typed. */
export function isMonth(text: string | null): text is string {
  if (!text || !/^\d{4}-(0[1-9]|1[0-2])$/.test(text)) return false;
  const year = Number(text.slice(0, 4));
  return year >= firstYear && year <= lastYear;
}

/** A month some months later, or earlier, kept inside the years the server takes. */
export function addMonths(month: string, months: number): string {
  const [year, number] = month.split('-').map(Number);
  const at = Math.min(lastYear * 12 + 11, Math.max(firstYear * 12, year * 12 + number - 1 + months));
  return `${Math.floor(at / 12)}-${String(at % 12 + 1).padStart(2, '0')}`;
}

/** `count` months in a row, from `month`. */
export const monthsFrom = (month: string, count: number): string[] => Array.from({ length: count }, (_, index) => addMonths(month, index));

const lengthOf = (month: string): number => {
  const [year, number] = month.split('-').map(Number);
  return new Date(Date.UTC(year, number, 0)).getUTCDate();
};

/** The first day of a month, and its last one. */
export const monthStart = (month: string): string => `${month}-01`;
export const monthEnd = (month: string): string => `${month}-${String(lengthOf(month)).padStart(2, '0')}`;

/** The days of a month, in order. */
export const daysOf = (month: string): string[] => Array.from({ length: lengthOf(month) }, (_, index) => addDays(monthStart(month), index));

/** The day of the week of a day: 0 is Sunday. */
export const weekdayOf = (day: string): number => new Date(`${day}T00:00:00Z`).getUTCDay();

/** The weeks of a month, Sunday first: seven places each, empty where the day is of another month. */
export function weeksOf(month: string): (string | null)[][] {
  const first = monthStart(month);
  const places: (string | null)[] = [
    ...Array.from({ length: weekdayOf(first) }, () => null),
    ...Array.from({ length: lengthOf(month) }, (_, index) => addDays(first, index)),
  ];
  while (places.length % 7 !== 0) places.push(null);
  return Array.from({ length: places.length / 7 }, (_, week) => places.slice(week * 7, week * 7 + 7));
}

/** The same day of the month some months away; the last one where the month is shorter (31/01 goes to 28/02). */
export function sameDayIn(day: string, months: number): string {
  const month = addMonths(monthOf(day), months);
  const last = monthEnd(month);
  const wanted = `${month}-${day.slice(8, 10)}`;
  return wanted > last ? last : wanted;
}
