/*
 * When the days open, in a training whose days open each on its own date: at midnight of the date in Brasília, wherever
 * the person is. The server decides what is open; here it is only said, and asked again once the date comes.
 */
import { addDays, brasiliaToday } from '@/access/dates';

/** The name the participant's pages know it by. */
export const todayInBrasilia = brasiliaToday;

/** "2026-12-10" -> "10/12". */
export const dayAndMonth = (date: string): string => `${date.slice(8, 10)}/${date.slice(5, 7)}`;

const weekday = new Intl.DateTimeFormat('pt-BR', { weekday: 'short', timeZone: 'UTC' });

/** When a day still to come opens: "amanhã", "qui, 10/12" ("hoje" once its date comes). */
export function opensWhen(date: string, now: Date = new Date()): string {
  if (date <= brasiliaToday(now)) return 'hoje';
  if (date === addDays(brasiliaToday(now), 1)) return 'amanhã';
  return `${weekday.format(new Date(`${date}T00:00:00Z`)).replace('.', '')}, ${dayAndMonth(date)}`;
}
