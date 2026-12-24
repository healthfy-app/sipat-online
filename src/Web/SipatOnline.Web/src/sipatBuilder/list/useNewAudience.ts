import { useEffect, useState } from 'react';
import { createSipatEvent, type AudienceTarget, type CompanyRegistry } from '@/api';
import type { UnitScope } from '@/trainings/audience/unitScope';
import { companyRegistry } from '@/collaborators/companyPeople';
import { getErrorMessage } from '@/lib/errorMessage';

/**
 * Who a new training is for, asked in its first step and saved with it; null until it is said. A unit chosen at the top
 * comes marked; with the whole company there, nothing does, and it has to be chosen.
 */
export function useNewAudience({ isNew, held, unitScope, setError }: {
  isNew: boolean; held: boolean; unitScope: UnitScope; setError: (error: string) => void;
}) {
  const [audience, setAudience] = useState<AudienceTarget[] | null>(null);
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  // a new training of a company that has units: its first step asks who it is for, starting on the unit at the top
  const asks = isNew && !held && unitScope.units.length > 0;
  const startsFor = unitScope.unitId;
  useEffect(() => {
    if (!asks) return;
    let current = true;
    setAudience(startsFor ? [{ unitId: startsFor, sectorId: null }] : null);
    companyRegistry().then(loaded => { if (current) setRegistry(loaded); }, (failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [asks, startsFor, setError]);
  const createTraining = (data: Parameters<typeof createSipatEvent>[0]) => createSipatEvent({ ...data, targets: audience ?? (unitScope.units.length > 0 ? undefined : []) });
  return { audience, setAudience, registry, setRegistry, asks, startsFor, createTraining };
}
