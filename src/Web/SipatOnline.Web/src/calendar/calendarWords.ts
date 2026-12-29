import { dayLabel } from '@/access/dates';
import type { OwnKind } from './calendarModel';

/*
 * The dates of the calendar in words. A day and a month are texts the server said (yyyy-MM-dd, yyyy-MM): they are read
 * at the UTC midnight they name, so the browser's own time zone never moves them.
 */

const at = (day: string) => new Date(`${day}T00:00:00Z`);
const monthFormat = new Intl.DateTimeFormat('pt-BR', { month: 'long', year: 'numeric', timeZone: 'UTC' });
const monthNameFormat = new Intl.DateTimeFormat('pt-BR', { month: 'long', timeZone: 'UTC' });
const weekdayAndDayFormat = new Intl.DateTimeFormat('pt-BR', { weekday: 'long', day: '2-digit', month: '2-digit', timeZone: 'UTC' });
const weekdayAndDateFormat = new Intl.DateTimeFormat('pt-BR', { weekday: 'long', day: '2-digit', month: '2-digit', year: 'numeric', timeZone: 'UTC' });
const shortWeekdayFormat = new Intl.DateTimeFormat('pt-BR', { weekday: 'short', timeZone: 'UTC' });
const weekdayFormat = new Intl.DateTimeFormat('pt-BR', { weekday: 'long', timeZone: 'UTC' });

/** dezembro de 2026 */
export const monthLabel = (month: string): string => monthFormat.format(at(`${month}-01`));

/** dezembro */
export const monthName = (month: string): string => monthNameFormat.format(at(`${month}-01`));

/** segunda-feira, 07/12 */
export const weekdayAndDay = (day: string): string => weekdayAndDayFormat.format(at(day));

/** segunda-feira, 07/12/2026 */
export const weekdayAndDate = (day: string): string => weekdayAndDateFormat.format(at(day));

/** 07/12 */
export const shortDay = (day: string): string => `${day.slice(8, 10)}/${day.slice(5, 7)}`;

/** 07/12/2026 a 11/12/2026; one date when both are the same day. */
export const periodLabel = (first: string, last: string): string => (first === last ? dayLabel(first) : `${dayLabel(first)} a ${dayLabel(last)}`);

// 01/01/2023 was a Sunday
const weekdayAt = (weekday: number) => at(`2023-01-0${weekday + 1}`);

/** The days of the week, Sunday first, as the head of a month writes them ("dom.") and as they are said ("domingo"). */
export const weekdays = Array.from({ length: 7 }, (_, weekday) => ({
  short: shortWeekdayFormat.format(weekdayAt(weekday)),
  long: weekdayFormat.format(weekdayAt(weekday)),
}));

/** What each kind of day is called, in the key of the calendar and wherever a day is told in words. */
export const kindNames: Record<OwnKind, string> = {
  day: 'Dia de treinamento',
  open: 'Treinamento aberto',
};
