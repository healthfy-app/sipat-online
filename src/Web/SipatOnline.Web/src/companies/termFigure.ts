import type { CompanyRenewals } from '@/api';
import { brasiliaToday, dayLabel, daysUntil } from '@/access/dates';
import type { LifeCompany } from './lifecycleLook';

/** The colour of the term: green while open, the warning tone in its last week, red once it ended. */
export type TermTone = 'open' | 'soon' | 'ended';

/**
 * Where the company stands, in plain words, split for the page: the main line ("Aberta até 17/01/2027"), what more it
 * needs saying, the days left (null when there is no count to show) and the tone they are shown in.
 */
export interface TermFigure { title: string; detail?: string; left: number | null; tone: TermTone | null }

export function termFigure({ company, stage }: LifeCompany): TermFigure {
  const until = company.accessUntil;
  const none = { left: null, tone: null };
  if (stage === 'waiting') return { title: 'Boleto esperando liberação', ...none };
  if (stage === 'noTerm') return { title: company.isDemo ? 'Demonstração sem último dia' : 'Sem último dia: a empresa nunca fecha', ...none };
  if (stage === 'inactive') return { title: 'Ninguém entra · nada foi apagado', detail: until ? `Prazo até ${dayLabel(until)}` : undefined, ...none };
  if (!until) return { title: '', ...none };
  if (stage === 'closed') return { title: `Encerrada em ${dayLabel(until)}`, detail: 'Só o administrador entra, para ler', left: null, tone: 'ended' };
  const left = daysUntil(until);
  if (stage === 'soon') return { title: `Vence em ${dayLabel(until)}`, left, tone: 'soon' };
  return { title: `Aberta até ${dayLabel(until)}`, left, tone: 'open' };
}

/** The day (yyyy-MM-dd, in Brasília) of a moment the server recorded. */
export const dayOf = (moment: string): string => brasiliaToday(new Date(moment));

/**
 * The first day of the term the company is in, when the records say it: the latest renewal, if it gave the current last
 * day, or else the purchase's first thirty days, if they are the last change and gave it. Anything else (a term moved by
 * hand, a renewal changed after it) has no start the page can trust, and no bar is drawn.
 */
export function periodStart(until: string | null | undefined, history: CompanyRenewals | null, today: string): string | null {
  if (!until || !history) return null;
  const latest = history.renewals[0];
  const bought = history.changes[0];
  const start = latest ? (latest.until === until ? dayOf(latest.at) : null)
    : bought?.detail.endsWith(`→${until} · compra`) ? dayOf(bought.at) : null;
  return start && start <= today && start <= until ? start : null;
}

/** How far the company is in its term: the day it is on, the days the term has, and the share of it gone, in percent. */
export function periodProgress(start: string, until: string): { day: number; days: number; percent: number } {
  const days = daysUntil(until) - daysUntil(start) + 1;
  const day = Math.min(days, 1 - daysUntil(start));
  return { day, days, percent: Math.min(100, Math.max(0, Math.round(day / days * 100))) };
}
