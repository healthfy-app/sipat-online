import { createContext, lazy, Suspense, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { planRequired, type CompanyCapabilities, type PlanRefusal } from '@/api';
import { reloadForNewVersion } from '@/lib/newVersion';
import { isLocked, lockOf, type PlanLock } from './offers';

// the window only comes to who meets something locked
const UpgradeDialog = lazy(() => import('./UpgradeDialog').catch(reloadForNewVersion));

interface PlanState {
  /** What the company can do; null while it loads, where there is no company, or when it could not be read. */
  capabilities: CompanyCapabilities | null;
  /** The plan was asked and answered (or failed): until then a page that may be locked waits instead of flashing open. */
  settled: boolean;
  companyName: string;
  /** Changing the plan is theirs to ask for: the administration's, not a coordinator's. */
  buys: boolean;
  /** Whether the plan holds this back. */
  locked: (lock: PlanLock) => boolean;
  /** Offers the upgrade that has it. */
  ask: (lock: PlanLock) => void;
}

const PlanContext = createContext<PlanState>({ capabilities: null, settled: true, companyName: '', buys: true, locked: () => false, ask: () => undefined });

/** The plan of the company on screen. Without a provider (the operation's own pages) nothing is locked. */
export const usePlan = (): PlanState => useContext(PlanContext);

/**
 * The plan of the company around its pages: what it holds back, and the one window that offers the upgrade, whether a
 * screen asked for it or the server refused something no screen had locked.
 */
export function PlanProvider({ capabilities, settled, companyName, buys = true, children }: {
  capabilities: CompanyCapabilities | null; settled: boolean; companyName: string; buys?: boolean; children: ReactNode;
}) {
  const [asked, setAsked] = useState<PlanLock | null>(null);
  const locked = useCallback((lock: PlanLock) => isLocked(capabilities, lock), [capabilities]);
  const ask = useCallback((lock: PlanLock) => setAsked(lock), []);

  // only on the pages of a company: the operation reads the refusal on its own screens
  const inCompany = capabilities !== null;
  useEffect(() => {
    if (!inCompany) return;
    const refused = (event: Event) => {
      const { feature, plan } = (event as CustomEvent<PlanRefusal>).detail;
      setAsked(current => current ?? lockOf(feature, plan));
    };
    window.addEventListener(planRequired, refused);
    return () => window.removeEventListener(planRequired, refused);
  }, [inCompany]);

  const value = useMemo(() => ({ capabilities, settled, companyName, buys, locked, ask }), [capabilities, settled, companyName, buys, locked, ask]);
  return <PlanContext.Provider value={value}>
    {children}
    {asked && <Suspense fallback={null}><UpgradeDialog companyName={companyName} lock={asked} onClose={() => setAsked(null)} plan={capabilities?.plan ?? null} /></Suspense>}
  </PlanContext.Provider>;
}
