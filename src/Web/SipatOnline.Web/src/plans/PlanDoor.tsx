import type { ReactNode } from 'react';
import LoadingState from '@/components/LoadingState';
import type { PlanLock } from './offers';
import { usePlan } from './PlanContext';
import TasteBanner from './TasteBanner';

/**
 * A page of the company that its plan may not have. It opens all the same, under the banner of the plan that has it, to
 * be gone through and tried: what would be kept answers with the upgrade (on the screen, and on the server).
 */
export default function PlanDoor({ lock, taste, children }: {
  lock: PlanLock;
  /** What is there to be tried, where the page itself cannot show without the plan. */
  taste?: ReactNode;
  children: ReactNode;
}) {
  const { locked, settled } = usePlan();
  // what may be locked never flashes open
  if (!settled) return <LoadingState>Carregando...</LoadingState>;
  if (!locked(lock)) return <>{children}</>;
  return <div className="grid grid-cols-[minmax(0,1fr)] gap-6">
    <TasteBanner lock={lock} />
    {taste ?? children}
  </div>;
}
