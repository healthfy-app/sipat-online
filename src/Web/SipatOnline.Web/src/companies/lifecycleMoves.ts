import { lifecycleStage, stages, type Stage, type StagedCompany } from './lifecycleStage';

/** What the operation does to take a company from one stage to another, each through a route that already exists. */
export type Move = 'open' | 'extend' | 'close' | 'reopen' | 'clear' | 'letIn' | 'block' | 'deactivate' | 'reactivate';

export type MovingCompany = StagedCompany & { isDemo?: boolean };

/** The moves of the date, from the stage a company is in to the one it goes to. */
const dated: Partial<Record<Stage, Partial<Record<Stage, Move>>>> = {
  noTerm: { open: 'open' },
  open: { open: 'extend', closed: 'close', noTerm: 'clear' },
  soon: { open: 'extend', closed: 'close', noTerm: 'clear' },
  closed: { open: 'reopen', noTerm: 'clear' },
};

/** Where an inactive company lands when turned back on: where its date puts it, Aberta for one near its end. */
export function landing(company: MovingCompany, today: string): Stage {
  const stage = lifecycleStage({ ...company, isActive: true, entry: null }, today);
  return stage === 'soon' ? 'open' : stage;
}

/**
 * The move that takes the company to a stage, or null when the rules have none. Nobody is put among the waiting ones (only
 * a purchase puts a company there) nor in the last seven days (that follows from the date). A demonstration is never closed:
 * its date moves like any other, but never to Encerrada.
 */
export function lifecycleMove(company: MovingCompany, today: string, to: Stage): Move | null {
  const from = lifecycleStage(company, today);
  // an open company stays open with a later last day; any other stage is already where it is
  if (from === to && to !== 'open') return null;
  if (from === 'waiting') return to === 'open' ? 'letIn' : to === 'inactive' ? 'block' : null;
  if (from === 'inactive') return to === landing(company, today) ? 'reactivate' : null;
  if (to === 'inactive') return 'deactivate';
  if (company.isDemo && to === 'closed') return null;
  return dated[from]?.[to] ?? null;
}

/** Every stage the company may go to, with the move that takes it there, in the order of {@link stages}. */
export function movesOf(company: MovingCompany, today: string): { to: Stage; move: Move }[] {
  return stages.flatMap(to => {
    const move = lifecycleMove(company, today, to);
    return move ? [{ to, move }] : [];
  });
}
