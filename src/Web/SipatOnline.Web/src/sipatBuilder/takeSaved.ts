import type { ProgramDay } from '@/api';
import { fromProgramDay, type DaySlots } from './model';
import type { BuilderState } from './useBuilderState';

/** What one save took with it. */
export type SentBoard = { name: string; days: DaySlots[]; limit: string; opensByDay: boolean };

/**
 * Puts the server's answer on the board, and answers whether nothing was edited while it went. What was edited stays,
 * still unsaved, only with the ids the server gave the new days, so the next save updates them instead of adding them
 * again. `takeAll`: an untouched board shows the days as the server keeps them.
 */
export function takeSaved({ latest, setDays, setDirty }: Pick<BuilderState, 'latest' | 'setDays' | 'setDirty'>, sent: SentBoard, saved: ProgramDay[], takeAll = false): boolean {
  const now = latest.current;
  const untouched = now.days === sent.days && now.name === sent.name && now.limit === sent.limit && now.opensByDay === sent.opensByDay;
  const idByKey = new Map(sent.days.map((day, index) => [day.key, saved[index]?.id]));
  const withIds = (days: DaySlots[]) => days.map(day => (day.id ? day : { ...day, id: idByKey.get(day.key) }));
  if (untouched && takeAll) setDays(saved.map(fromProgramDay));
  else {
    setDays(withIds);
    // a save that was waiting for this one reads the board before the next render
    latest.current = { ...now, days: withIds(now.days) };
  }
  if (untouched) setDirty(false);
  return untouched;
}
