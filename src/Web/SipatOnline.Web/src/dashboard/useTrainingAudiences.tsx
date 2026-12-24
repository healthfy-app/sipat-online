import type { CompanyRegistry } from '../api';
import AudienceNames from '@/trainings/audience/AudienceNames';
import type { UnitScope } from '@/trainings/audience/unitScope';
import { forWhom, useAudiences } from '@/trainings/audience/useAudiences';

/** Who each training is for, in a company that has units to tell apart: on screen and, in words, for the spreadsheet. */
export function useTrainingAudiences(registry: CompanyRegistry | null, unitScope: UnitScope, currentId: string | undefined) {
  const audiences = useAudiences();
  const told = (id: string | undefined) => {
    const groups = id ? audiences.get(id) : undefined;
    return groups && registry && unitScope.units.length > 0 ? { groups, registry } : null;
  };
  const audienceOf = (id: string | undefined) => {
    const found = told(id);
    return found ? <AudienceNames {...found.groups} registry={found.registry} /> : null;
  };
  const current = told(currentId);
  return { audienceOf, audience: audienceOf(currentId), audienceText: () => (current ? forWhom(current.groups, current.registry) : undefined) };
}
