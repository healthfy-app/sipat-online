import type { SipatEvent } from '@/api';
import { addDays, dayDuration, dayVideoCounts, isValidDate, type Catalog, type DaySlots } from './model';

/** The first and the last dated day, and the limit date shown: the one chosen, never behind the last day. */
export function datesOf(days: DaySlots[], limit: string) {
  const dated = days.map(day => day.date).filter(isValidDate).sort();
  const firstDate = dated[0] ?? '';
  const lastDate = dated[dated.length - 1] ?? '';
  const shownLimit = lastDate && (!isValidDate(limit) || limit < lastDate) ? lastDate : limit;
  return { firstDate, lastDate, shownLimit };
}

/** A limit behind the last day would end the training before its days: it follows the last day then. */
export function endsOnOf(lastDate: string, limit: string): string | null {
  return lastDate ? (isValidDate(limit) && limit > lastDate ? limit : lastDate) : null;
}

/** The training with the period of what was just saved: it ends the day after its last one. */
export function withPeriod(event: SipatEvent, firstDate: string, lastDate: string, endsOn: string | null): SipatEvent {
  return firstDate && lastDate ? { ...event, startsAt: `${firstDate}T00:00:00.000Z`, endsAt: `${addDays(endsOn ?? lastDate, 1)}T00:00:00.000Z` } : event;
}

/** A new start carries every day with it, keeping the gaps between them. */
export function shiftDays(days: DaySlots[], firstDate: string, next: string) {
  const shift = firstDate ? Math.round((Date.parse(`${next}T00:00:00Z`) - Date.parse(`${firstDate}T00:00:00Z`)) / 86_400_000) : 0;
  return { shift, days: days.map((day, index) => ({ ...day, date: firstDate ? (isValidDate(day.date) ? addDays(day.date, shift) : day.date) : addDays(next, index) })) };
}

/** What the summary on top counts in the days. */
export function totalsOf(days: DaySlots[], catalog: Catalog | null) {
  if (!catalog) return { videos: 0, extras: 0, games: 0, time: 0 };
  return {
    videos: days.reduce((sum, day) => sum + dayVideoCounts(day.videos.filter((id): id is string => !!id), catalog).house, 0),
    extras: days.reduce((sum, day) => sum + dayVideoCounts(day.videos.filter((id): id is string => !!id), catalog).extras, 0),
    games: days.reduce((sum, day) => sum + day.games.filter(Boolean).length, 0),
    time: days.reduce((sum, day) => sum + dayDuration(day, catalog), 0),
  };
}
