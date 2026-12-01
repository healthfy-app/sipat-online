import { copySipatPlan, createSipatEvent, type AudienceTarget, type SipatEvent } from '@/api';

/**
 * A new draft with the same days, videos, games and cover; the dates are set on the copy. It is for the same people, or,
 * when the one it comes from is not theirs to change, for the groups given.
 */
export async function duplicateTraining(event: Pick<SipatEvent, 'id' | 'title' | 'description'>, options: { hasDays: boolean; targets?: AudienceTarget[] }): Promise<string> {
  const today = new Date().toISOString().slice(0, 10);
  const tomorrow = new Date(Date.now() + 86_400_000).toISOString().slice(0, 10);
  const copy = await createSipatEvent({
    title: `${event.title} (cópia)`.slice(0, 200), description: event.description, startsAt: `${today}T00:00:00.000Z`, endsAt: `${tomorrow}T00:00:00.000Z`,
    ...(options.targets ? { targets: options.targets } : { audienceFrom: event.id }),
  });
  if (options.hasDays) await copySipatPlan(copy.id, event.id);
  return copy.id;
}

/** What a copy for whoever looks after only some units is for: the unit chosen at the top, or all of theirs. */
export const myGroups = (scope: { unitId: string | null; units: { id: string }[] }): AudienceTarget[] =>
  (scope.unitId ? [scope.unitId] : scope.units.map(unit => unit.id)).map(unitId => ({ unitId, sectorId: null }));
