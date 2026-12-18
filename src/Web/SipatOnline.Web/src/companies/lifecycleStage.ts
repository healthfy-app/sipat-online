import { addDays, warningDays } from '@/access/dates';
import type { EntryState, PlatformCompanyOverview } from '@/api';

/** Where a company is in its life: one stage each, decided in the order of {@link lifecycleStage}. */
export type Stage = 'waiting' | 'open' | 'soon' | 'closed' | 'noTerm' | 'inactive';

/** The stages in the order their moves are offered: the main path, then the ones off it. */
export const stages: Stage[] = ['waiting', 'open', 'soon', 'closed', 'noTerm', 'inactive'];

/** What decides the stage: what the list of companies already brings, and the entry of the order that opened it, if any. */
export type StagedCompany = Pick<PlatformCompanyOverview, 'isActive' | 'accessUntil'> & { entry?: EntryState | null };

/**
 * The stage of a company on a day (yyyy-MM-dd, in Brasília). One whose boleto waits for the operation is off until it is
 * let in: it waits, nobody turned it off. Then the inactive ones, the ones with no term, the closed ones (last day before
 * today), the ones within the week the panel already warns about (the last day included) and, last, the open ones.
 */
export function lifecycleStage(company: StagedCompany, today: string): Stage {
  if (company.entry === 'Waiting') return 'waiting';
  if (!company.isActive) return 'inactive';
  const until = company.accessUntil;
  if (!until) return 'noTerm';
  if (until < today) return 'closed';
  return until <= addDays(today, warningDays) ? 'soon' : 'open';
}
