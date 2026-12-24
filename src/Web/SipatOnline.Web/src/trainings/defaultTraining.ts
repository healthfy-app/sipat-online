import { trainingEnded, trainingStarted } from '@/access/dates';

/** What is needed to tell which training to open first. */
export interface TrainingTiming {
  id: string;
  startsAt: string;
  endsAt: string;
  status: 'Draft' | 'Published' | 'Cancelled';
  hasDays: boolean;
}

// a training without a date sorts as the oldest, so a missing date never breaks the order
const time = (value: string) => { const at = new Date(value).getTime(); return Number.isNaN(at) ? -Infinity : at; };
// without a start date it is not one that is still to come; without an end date it is over
const started = (item: TrainingTiming, now: Date) => time(item.startsAt) === -Infinity || trainingStarted(item.startsAt, now);
const ended = (item: TrainingTiming, now: Date) => time(item.endsAt) === -Infinity || trainingEnded(item.endsAt, now);
const byStart = (a: TrainingTiming, b: TrainingTiming) => (time(a.startsAt) - time(b.startsAt)) || 0;

/** The order of the training chips: running (started first first), then the next to start, then the finished (newest first). */
export function orderTrainings<T extends TrainingTiming>(items: readonly T[], now: Date = new Date()): T[] {
  const rank = (item: T) => (!started(item, now) ? 1 : ended(item, now) ? 2 : 0);
  return [...items].sort((a, b) => rank(a) - rank(b) || (rank(a) === 2 ? -byStart(a, b) : byStart(a, b)));
}

/**
 * The training shown first: among the running ones that have days, the one that started first (it tends to end first);
 * else the next to start; else the most recent one.
 */
export function pickDefaultTraining<T extends TrainingTiming>(items: readonly T[], now: Date = new Date()): T | undefined {
  const published = items.filter(item => item.status === 'Published');
  const running = published.filter(item => time(item.startsAt) > -Infinity && started(item, now) && !ended(item, now));
  const first = [...running.filter(item => item.hasDays)].sort(byStart)[0] ?? [...running].sort(byStart)[0];
  if (first) return first;
  const next = published.filter(item => !started(item, now)).sort(byStart)[0];
  if (next) return next;
  const live = items.filter(item => item.status !== 'Draft' && item.status !== 'Cancelled');
  return [...(live.length > 0 ? live : items)].sort(byStart).at(-1);
}
