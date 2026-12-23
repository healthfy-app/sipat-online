import type { CompanyCapabilities, SipatEvent, SipatPlanSummary } from '@/api';
import { isLocked } from '@/plans/offers';

/** Who is on the board and what they may do on it, from the address, the plan and the training. */
export function builderMode({ template, canEditThemes, isNew, capabilities, demonstration, sipat, plans }: {
  template: boolean; canEditThemes: boolean; isNew: boolean; capabilities: CompanyCapabilities | null;
  /** The address asks to build it on a plan that does not. */
  demonstration: boolean; sipat: SipatEvent | null; plans: SipatPlanSummary[];
}) {
  // the company's own side of the board, where what the plan does not have shows with a lock (the operation's has none)
  const company = !template && !canEditThemes;
  // a plan whose trainings are the operation's: the company sees the grid, and changes nothing of it
  const held = company && isLocked(capabilities, 'grid');
  // building it on that plan is a demonstration: the whole board moves, and nothing of it is kept
  const tasting = held && demonstration;
  const fixed = held && !tasting;
  // it also reaches others: a coordinator sees it, and nothing here changes it
  const watched = !!sipat && plans.find(plan => plan.sipatEventId === sipat.id)?.own === false;
  const cancelled = sipat?.status === 'Cancelled';
  const published = sipat?.status === 'Published';
  return { template, canEditThemes, isNew, company, held, tasting, fixed, watched, cancelled, published };
}

export type BuilderMode = ReturnType<typeof builderMode>;
