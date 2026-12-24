import { addDays, brasiliaToday } from '@/access/dates';
import { ApiError, copySipatPlan, createSipatEvent, type AudienceTarget, type SipatEvent } from '@/api';
import { limits } from '@/lib/limits';

const asCopy = (title: string) => `${title} (cópia)`;

/** The name of a copy: the title, cut (never in the middle of an emoji) so that saying it is a copy still fits, as the server names its own. */
export const copyTitle = (title: string) =>
  asCopy(title.slice(0, limits.trainingTitle - asCopy('').length).replace(/[\uD800-\uDBFF]$/, ''));

// copies made whose days did not come, by the training copied: the next try goes on from one instead of making another
const unfinished = new Map<string, string>();

/**
 * A new draft with the same days, videos, games and cover; the dates are set on the copy. It is for the same people, or,
 * when the one it comes from is not theirs to change, for the groups given. `run` makes each call for who it is (the
 * operation, from its own list: a call in the company each time).
 */
export async function duplicateTraining(event: Pick<SipatEvent, 'id' | 'title' | 'description'>, { hasDays, targets, run = call => call() }: {
  hasDays: boolean; targets?: AudienceTarget[]; run?: <Answer>(call: () => Promise<Answer>) => Promise<Answer>;
}): Promise<string> {
  const today = brasiliaToday();
  const tomorrow = addDays(today, 1);
  const copy = unfinished.get(event.id) ?? (await run(() => createSipatEvent({
    title: copyTitle(event.title), description: event.description, startsAt: `${today}T00:00:00.000Z`, endsAt: `${tomorrow}T00:00:00.000Z`,
    ...(targets ? { targets } : { audienceFrom: event.id }),
  }))).id;
  if (!hasDays) return copy;
  unfinished.set(event.id, copy);
  try {
    await run(() => copySipatPlan(copy, event.id));
  } catch (failure) {
    // deleted meanwhile: the next try makes another
    if (failure instanceof ApiError && failure.status === 404) unfinished.delete(event.id);
    throw failure;
  }
  unfinished.delete(event.id);
  return copy;
}

/** What a copy for whoever looks after only some units is for: the unit chosen at the top, or all of theirs. */
export const myGroups = (scope: { unitId: string | null; units: { id: string }[] }): AudienceTarget[] =>
  (scope.unitId ? [scope.unitId] : scope.units.map(unit => unit.id)).map(unitId => ({ unitId, sectorId: null }));
