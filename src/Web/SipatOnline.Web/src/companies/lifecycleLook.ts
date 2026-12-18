import type { EntryRow, PlatformCompanyOverview } from '@/api';
import type { Move } from './lifecycleMoves';
import type { Stage } from './lifecycleStage';

/** How a stage is shown: its name, its colour (the dot of the trail and the badge) and the halo around the current dot. */
export interface StageLook { name: string; bar: string; badge: string; halo: string }

export const stageLooks: Record<Stage, StageLook> = {
  waiting: { name: 'Aguardando liberação', bar: 'bg-amber-400', badge: 'bg-amber-50 text-amber-800 ring-amber-200', halo: 'ring-amber-100' },
  open: { name: 'Aberta', bar: 'bg-emerald-500', badge: 'bg-emerald-50 text-emerald-800 ring-emerald-200', halo: 'ring-emerald-100' },
  soon: { name: 'Vence em 7 dias', bar: 'bg-orange-500', badge: 'bg-orange-50 text-orange-800 ring-orange-200', halo: 'ring-orange-100' },
  closed: { name: 'Encerrada', bar: 'bg-slate-500', badge: 'bg-slate-100 text-slate-700 ring-slate-300', halo: 'ring-slate-200' },
  noTerm: { name: 'Sem prazo', bar: 'bg-sky-500', badge: 'bg-sky-50 text-sky-800 ring-sky-200', halo: 'ring-sky-100' },
  inactive: { name: 'Inativa', bar: 'bg-zinc-400', badge: 'bg-zinc-100 text-zinc-600 ring-zinc-300', halo: 'ring-zinc-200' },
};

/** What each move is called where it is chosen. */
export const moveNames: Record<Move, string> = {
  open: 'Dar um prazo',
  extend: 'Prorrogar',
  close: 'Encerrar hoje',
  reopen: 'Reabrir',
  clear: 'Sem prazo',
  letIn: 'Liberar',
  block: 'Bloquear',
  deactivate: 'Inativar',
  reactivate: 'Reativar',
};

/** A company in its lifecycle: what the list of companies says, its stage, and the order that waits for the operation, if any. */
export interface LifeCompany {
  company: PlatformCompanyOverview; stage: Stage; entry: EntryRow | null;
  /** Another SIPAT of it was bought by boleto and waits for the operation in Pendentes. */
  renewalWaiting?: boolean;
}

/** Said on the window after the operation moved a company: what shows the company (its sidebar card) reads it again. */
export const companyChanged = 'sipat:company-changed';
