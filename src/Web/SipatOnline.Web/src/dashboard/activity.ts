import type { LearningParticipantProgress } from '../api';
import { addDays, brasiliaToday } from '../access/dates';

/** A date of Brasília (yyyy-MM-dd) and the people something happened to on it. */
export interface DatePeople { date: string; people: ReadonlySet<string> }

type Access = Pick<LearningParticipantProgress, 'participantId' | 'lastAccessedAt'>;

/**
 * Who came in on each of the last `days` days (today included), from the last access of each of their days. A person is
 * there once a day however many days of training they opened. A day nobody came in has nobody.
 */
export function activeParticipantsByDay(participation: readonly Access[], days = 14, today: Date = new Date()): DatePeople[] {
  const people = new Map<string, Set<string>>();
  for (const row of participation) {
    if (!row.lastAccessedAt) continue;
    const key = brasiliaToday(new Date(row.lastAccessedAt));
    (people.get(key) ?? people.set(key, new Set()).get(key)!).add(row.participantId);
  }
  const last = brasiliaToday(today);
  return Array.from({ length: days }, (_, index) => {
    const date = addDays(last, index - (days - 1));
    return { date, people: people.get(date) ?? new Set() };
  });
}

/** Who came in at some moment of the last `days` days, counted by the hour and not by the date. */
export const activeInLastDays = (participation: readonly Access[], days: number, now: number = Date.now()): ReadonlySet<string> =>
  new Set(participation.filter(row => row.lastAccessedAt && now - Date.parse(row.lastAccessedAt) < days * 86_400_000).map(row => row.participantId));

/** The total time watched, in milliseconds, across the rows. */
export function totalWatchedMilliseconds(participation: readonly Pick<LearningParticipantProgress, 'watchedMilliseconds'>[]): number {
  return participation.reduce((sum, row) => sum + (row.watchedMilliseconds ?? 0), 0);
}
