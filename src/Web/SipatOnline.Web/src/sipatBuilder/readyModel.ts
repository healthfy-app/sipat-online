import type { ReadyTraining } from '@/api';
import { addDays, dayFromTitle, type DaySlots } from './model';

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

/** Today where the person is ("2026-12-01"). */
export const today = (now = new Date()): string => [now.getFullYear(), now.getMonth() + 1, now.getDate()].map(part => String(part).padStart(2, '0')).join('-');

/** The next Monday after today: when a training usually starts. */
export const nextMonday = (now = new Date()): string => addDays(today(now), (8 - now.getDay()) % 7 || 7);
