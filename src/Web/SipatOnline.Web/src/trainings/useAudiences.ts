import { useEffect, useState } from 'react';
import { listSipatPlans, type AudienceTarget, type CompanyRegistry } from '@/api';
import { audienceLabel } from './audienceLabel';

/** Who a training is for; `own` false: it also reaches others, who are not for whoever looks to know. */
interface TrainingGroups { targets: readonly AudienceTarget[]; own: boolean }

const none: ReadonlyMap<string, TrainingGroups> = new Map();

/** Who each training of the company is for, by its id. Empty while it is not known, or for who cannot read it. */
export function useAudiences(): ReadonlyMap<string, TrainingGroups> {
  const [audiences, setAudiences] = useState<ReadonlyMap<string, TrainingGroups>>(none);
  useEffect(() => {
    let current = true;
    Promise.resolve().then(() => listSipatPlans()).then(
      plans => { if (current && Array.isArray(plans)) setAudiences(new Map(plans.map(plan => [plan.sipatEventId, { targets: plan.targets ?? [], own: plan.own !== false }]))); },
      () => undefined);
    return () => { current = false; };
  }, []);
  return audiences;
}

/** Who it is for, in one line: what a coordinator only sees is the company's, and is not told which other units it has. */
export const forWhom = ({ targets, own }: TrainingGroups, registry: Pick<CompanyRegistry, 'units' | 'sectors'>): string =>
  (own ? audienceLabel(targets, registry) : 'Da empresa');
