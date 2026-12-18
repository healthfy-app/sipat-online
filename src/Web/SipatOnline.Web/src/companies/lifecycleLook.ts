import { dayLabel } from '@/access/dates';
import type { EntryRow, PlatformCompanyOverview } from '@/api';
import type { Move } from './lifecycleMoves';
import type { Stage } from './lifecycleStage';

/** How a stage is shown: its name, the name of its box, what it means, and its colour, only on the top of the box and on the badge. */
export interface StageLook { name: string; box: string; hint: string; bar: string; badge: string }

export const stageLooks: Record<Stage, StageLook> = {
  waiting: { name: 'Aguardando liberação', box: 'Aguardando liberação', hint: 'Compraram por boleto e esperam você liberar.', bar: 'bg-amber-400', badge: 'bg-amber-50 text-amber-800 ring-amber-200' },
  open: { name: 'Aberta', box: 'Aberta', hint: 'Usam o portal normalmente.', bar: 'bg-emerald-500', badge: 'bg-emerald-50 text-emerald-800 ring-emerald-200' },
  soon: { name: 'Vence em 7 dias', box: 'Vence em 7 dias', hint: 'O administrador já vê o aviso para fazer outra SIPAT.', bar: 'bg-orange-500', badge: 'bg-orange-50 text-orange-800 ring-orange-200' },
  closed: { name: 'Encerrada', box: 'Encerrada', hint: 'Só o administrador entra, e só para ler e baixar.', bar: 'bg-slate-500', badge: 'bg-slate-100 text-slate-700 ring-slate-300' },
  noTerm: { name: 'Sem prazo', box: 'Sem prazo', hint: 'Nunca fecham. As antigas e as demonstrações.', bar: 'bg-sky-500', badge: 'bg-sky-50 text-sky-800 ring-sky-200' },
  inactive: { name: 'Inativa', box: 'Inativas', hint: 'Ninguém entra. Nada foi apagado.', bar: 'bg-zinc-400', badge: 'bg-zinc-100 text-zinc-600 ring-zinc-300' },
};

/** What each move is called where it is chosen. */
export const moveNames: Record<Move, string> = {
  open: 'Dar um prazo',
  extend: 'Prorrogar',
  close: 'Encerrar hoje',
  reopen: 'Reabrir',
  clear: 'Sem prazo',
  letIn: 'Liberar a entrada',
  block: 'Bloquear a entrada',
  deactivate: 'Inativar',
  reactivate: 'Reativar',
};

/** A company on the lifecycle screen: what the list of companies says, its stage, and the order that waits for the operation, if any. */
export interface LifeCompany {
  company: PlatformCompanyOverview; stage: Stage; entry: EntryRow | null;
  /** Another SIPAT of it was bought by boleto and waits for the operation in Pendentes. */
  renewalWaiting?: boolean;
}

/** "aberta até 15/01/2027", or that it has no term. */
export function termOf(company: PlatformCompanyOverview): string {
  if (!company.accessUntil) return company.isDemo ? 'sem prazo · demonstração' : 'sem prazo';
  return `aberta até ${dayLabel(company.accessUntil)}`;
}
