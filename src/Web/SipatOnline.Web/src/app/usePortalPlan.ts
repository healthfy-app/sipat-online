import { useCallback, useEffect, useRef, useState } from 'react';
import { companyClosed, getCompanyCapabilities, type ClosedRefusal, type CompanyCapabilities } from '../api';

/** What the company can do and its plan, read again when it may have changed; and the refusal that says the SIPAT is over. */
export function usePortalPlan({ manages, administers, onRefreshSession }: {
  manages: boolean; administers: boolean; onRefreshSession: () => void;
}) {
  const [capabilities, setCapabilities] = useState<CompanyCapabilities | null>(null);
  const [planSettled, setPlanSettled] = useState(false);
  // one read at a time: a refusal that comes during a read must not start another
  const reading = useRef(false);
  const readPlan = useCallback(() => {
    if (!manages || reading.current) return;
    reading.current = true;
    getCompanyCapabilities().then(setCapabilities, () => undefined).finally(() => { reading.current = false; setPlanSettled(true); });
  }, [manages]);
  useEffect(() => { readPlan(); }, [readPlan]);
  // the server says the SIPAT is over (a session left open at the turn of the day): the people of the company get the closed
  // screen; the administration reads the term again, and its panel shows the strip and the locks
  const [closedRefusal, setClosedRefusal] = useState<ClosedRefusal | null>(null);
  useEffect(() => {
    const refused = (event: Event) => { if (administers) readPlan(); else setClosedRefusal((event as CustomEvent<ClosedRefusal>).detail); };
    window.addEventListener(companyClosed, refused);
    return () => window.removeEventListener(companyClosed, refused);
  }, [administers, readPlan]);
  // the operation changed the plan meanwhile: coming back to the tab is enough to have it
  useEffect(() => {
    const back = () => { if (document.visibilityState === 'visible') { readPlan(); onRefreshSession(); } };
    document.addEventListener('visibilitychange', back);
    return () => document.removeEventListener('visibilitychange', back);
  }, [readPlan, onRefreshSession]);
  return { capabilities, planSettled, closedRefusal };
}
