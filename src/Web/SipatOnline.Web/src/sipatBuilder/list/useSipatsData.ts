import { useEffect, useMemo, useState } from 'react';
import { listReadyTrainings, listSipatPlans, type CompanyRegistry, type ReadyTraining, type SipatEvent, type SipatPlanSummary } from '@/api';
import { companyRegistry } from '@/collaborators/companyPeople';
import { getErrorMessage } from '@/lib/errorMessage';
import { listAllSipatEvents } from './listAllSipatEvents';

/** What the list of trainings reads: the trainings, their plans, the units and, for who takes them, the ready ones. */
export function useSipatsData({ held, mine }: { held: boolean; mine: boolean }) {
  const [events, setEvents] = useState<SipatEvent[] | null>(null);
  const [plans, setPlans] = useState<SipatPlanSummary[]>([]);
  // the units and sectors, to say who each training is for; the list works without them
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  // the operation's trainings the company can take, on a plan that takes them (null while they load)
  const [ready, setReady] = useState<ReadyTraining[] | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    let current = true;
    companyRegistry().then(loaded => { if (current) setRegistry(loaded); }, () => undefined);
    Promise.all([listAllSipatEvents(), listSipatPlans()])
      .then(([loaded, summaries]) => { if (current) { setEvents(loaded); setPlans(summaries); } })
      .catch((failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, []);

  useEffect(() => {
    // the ready ones are taken for the whole company, by its administration
    if (!held || mine) return;
    let current = true;
    listReadyTrainings().then(loaded => { if (current) setReady(loaded); }, () => { if (current) setReady([]); });
    return () => { current = false; };
  }, [held, mine]);

  const summaries = useMemo(() => new Map(plans.map(item => [item.sipatEventId, item])), [plans]);
  return { events, setEvents, setPlans, summaries, registry, ready, error, setError };
}

export type SipatsData = ReturnType<typeof useSipatsData>;
