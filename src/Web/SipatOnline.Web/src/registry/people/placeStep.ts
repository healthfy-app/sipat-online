import type { PeoplePlace } from '@/api';
import type { DrillStep } from '@/drill/drillSteps';

/** The step to who is in a place of the company: a unit, a sector, a sector of a unit or, with nothing said, all of it. */
export const placeKind = 'pessoas';
export const placeStep = ({ unitId = '', sectorId }: PeoplePlace = {}): DrillStep =>
  ({ kind: placeKind, about: sectorId ? `${unitId}_${sectorId}` : unitId || undefined });

/** The place such a step is about. */
export function placeAbout(about: string): PeoplePlace {
  const [unitId, sectorId] = about.split('_');
  return { unitId: unitId || undefined, sectorId };
}
