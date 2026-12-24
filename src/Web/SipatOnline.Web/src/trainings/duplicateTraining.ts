import { addDays, brasiliaToday } from '@/access/dates';
import { copySipatPlan, createSipatEvent, type AudienceTarget, type SipatEvent } from '@/api';
import { limits } from '@/lib/limits';

const asCopy = (title: string) => `${title} (cópia)`;

/** The name of a copy: the title, cut (never in the middle of an emoji) so that saying it is a copy still fits, as the server names its own. */
export const copyTitle = (title: string) =>
  asCopy(title.slice(0, limits.trainingTitle - asCopy('').length).replace(/[\uD800-\uDBFF]$/, ''));

/**
 * A new draft with the same days, videos, games and cover; the dates are set on the copy. It is for the same people, or,
 * when the one it comes from is not theirs to change, for the groups given.
 */
export async function duplicateTraining(event: Pick<SipatEvent, 'id' | 'title' | 'description'>, options: { hasDays: boolean; targets?: AudienceTarget[] }): Promise<string> {
  const today = brasiliaToday();
  const tomorrow = addDays(today, 1);
  const copy = await createSipatEvent({
    title: copyTitle(event.title), description: event.description, startsAt: `${today}T00:00:00.000Z`, endsAt: `${tomorrow}T00:00:00.000Z`,
    ...(options.targets ? { targets: options.targets } : { audienceFrom: event.id }),
  });
  if (options.hasDays) await copySipatPlan(copy.id, event.id);
  return copy.id;
}

/** What a copy for whoever looks after only some units is for: the unit chosen at the top, or all of theirs. */
export const myGroups = (scope: { unitId: string | null; units: { id: string }[] }): AudienceTarget[] =>
  (scope.unitId ? [scope.unitId] : scope.units.map(unit => unit.id)).map(unitId => ({ unitId, sectorId: null }));
