import { brasiliaToday } from '@/access/dates';
import type { ReadyTraining } from '@/api';
import { addDays, dayFromTitle, type DaySlots } from '@/sipatBuilder/model';

/** The days of a training of the operation as the board shows them. */
export const daysOf = (ready: ReadyTraining): DaySlots[] => ready.days.map((day, index) => dayFromTitle(index, '', day.title, day.videoIds));

/** The dates of its days, one after the other from the first; on weekdays only, when asked (the server dates them the same). */
export function datesFrom(first: string, count: number, weekdaysOnly: boolean): string[] {
  const dates: string[] = [];
  for (let date = first; dates.length < count; date = addDays(date, 1)) {
    const weekday = new Date(`${date}T00:00:00Z`).getUTCDay();
    if (!weekdaysOnly || (weekday !== 0 && weekday !== 6)) dates.push(date);
  }
  return dates;
}

/** The next Monday after today, in Brasília: when a training usually starts. */
export function nextMonday(now = new Date()): string {
  const today = brasiliaToday(now);
  return addDays(today, (8 - new Date(`${today}T00:00:00Z`).getUTCDay()) % 7 || 7);
}
