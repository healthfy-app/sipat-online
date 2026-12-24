import { createContext, lazy, Suspense, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { planRequired, type CompanyCapabilities, type PlanRefusal } from '@/api';
import { reloadForNewVersion } from '@/lib/newVersion';
import { daysUntil } from '@/access/dates';
import type { Shut } from '@/access/ExplainDialog';
import { isLocked, lockOf, type PlanLock } from './offers';

// the windows only come to who meets something locked
const UpgradeDialog = lazy(() => import('./UpgradeDialog').catch(reloadForNewVersion));
const ExplainDialog = lazy(() => import('@/access/ExplainDialog').catch(reloadForNewVersion));

/** When the company's SIPAT closes: the date the server said (null: no term), whether it has passed, and the days left. */
export interface Access { accessUntil: Date | null; closed: boolean; daysLeft: number | null }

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
  /** The last open day as the server said it (yyyy-MM-dd), or null without a term. */
  accessDay: string | null;
  access: Access;
  /** The operation, inside a company: it sees the term but is never held by it. */
  operator: boolean;
  /** The SIPAT is over: the company's people only read. Never the operation. */
  readOnly: boolean;
  /** The company has a term: its ended trainings are frozen (the operation's are not). */
  termed: boolean;
  /** Says why a gray lock is there. */
  explain: (about: Shut) => void;
}

const noAccess: Access = { accessUntil: null, closed: false, daysLeft: null };

const PlanContext = createContext<PlanState>({ capabilities: null, settled: true, companyName: '', buys: true, locked: () => false, ask: () => undefined, accessDay: null, access: noAccess, operator: false, readOnly: false, termed: false, explain: () => undefined });

/** The plan of the company on screen. Without a provider (the operation's own pages) nothing is locked. */
export const usePlan = (): PlanState => useContext(PlanContext);

/** When the SIPAT of the company on screen closes. */
export const useAccess = (): Access => useContext(PlanContext).access;

/**
 * The plan of the company around its pages: what it holds back, and the one window that offers the upgrade, whether a
 * screen asked for it or the server refused something no screen had locked.
 */
export function PlanProvider({ capabilities, settled, companyName, buys = true, operator = false, children }: {
  capabilities: CompanyCapabilities | null; settled: boolean; companyName: string; buys?: boolean; operator?: boolean; children: ReactNode;
}) {
  const [asked, setAsked] = useState<PlanLock | null>(null);
  const [explained, setExplained] = useState<Shut | null>(null);
  const accessDay = capabilities?.accessUntil ?? null;
  const closed = !!capabilities?.closed;
  const access = useMemo<Access>(() => (accessDay
    ? { accessUntil: new Date(`${accessDay}T00:00:00-03:00`), closed, daysLeft: daysUntil(accessDay) }
    : noAccess), [accessDay, closed]);
  const explain = useCallback((about: Shut) => setExplained(about), []);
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

  const value = useMemo(() => ({
    capabilities, settled, companyName, buys, locked, ask, accessDay, access, operator, explain,
    readOnly: closed && !operator, termed: accessDay !== null && !operator,
  }), [capabilities, settled, companyName, buys, locked, ask, accessDay, access, operator, explain, closed]);
  return <PlanContext.Provider value={value}>
    {children}
    {explained && <Suspense fallback={null}><ExplainDialog about={explained} accessUntil={accessDay} canRenew={buys && !operator} company={companyName} onClose={() => setExplained(null)} /></Suspense>}
    {asked && <Suspense fallback={null}><UpgradeDialog companyName={companyName} lock={asked} onClose={() => setAsked(null)} plan={capabilities?.plan ?? null} /></Suspense>}
  </PlanContext.Provider>;
}
