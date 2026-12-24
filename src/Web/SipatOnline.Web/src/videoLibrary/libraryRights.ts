import type { usePlan } from '@/plans/PlanContext';

/** What who is on the page may send: the operation always sends; a company, when its plan has its own videos. */
export function libraryRights(company: boolean, plan: ReturnType<typeof usePlan>, room: { canSend: boolean; termsAccepted: boolean } | null) {
  // on a plan without them the page is there to be tried: the files chosen open the upgrade
  const tasting = company && plan.locked('videos');
  const canSend = !company || tasting || !!room?.canSend;
  const needsTerms = company && !tasting && !!room && !room.termsAccepted;
  const outOfPlan = company && !tasting && !!room && !room.canSend;
  return { tasting, canSend, needsTerms, outOfPlan };
}
