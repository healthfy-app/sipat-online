import { useEffect, useState } from 'react';
import { listSipatPlans, type AudienceTarget } from '@/api';

const none: ReadonlyMap<string, AudienceTarget[]> = new Map();

/** Who each training of the company is for, by its id. Empty while it is not known, or for who cannot read it. */
export function useAudiences(): ReadonlyMap<string, AudienceTarget[]> {
  const [audiences, setAudiences] = useState<ReadonlyMap<string, AudienceTarget[]>>(none);
  useEffect(() => {
    let current = true;
    Promise.resolve().then(() => listSipatPlans()).then(
      plans => { if (current && Array.isArray(plans)) setAudiences(new Map(plans.map(plan => [plan.sipatEventId, plan.targets ?? []]))); },
      () => undefined);
    return () => { current = false; };
  }, []);
  return audiences;
}
