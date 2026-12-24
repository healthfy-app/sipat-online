import { trainingEnded, trainingStarted } from '@/access/dates';
import type { SipatEvent } from '@/api';

/** Where a SIPAT is in its life: built, published, running or over. */
export type SipatPhase = 'draft' | 'created' | 'published' | 'running' | 'finished' | 'cancelled';

export const phaseLabel: Record<SipatPhase, { text: string; variant: 'default' | 'success' | 'warning' | 'neutral' | 'outline' }> = {
  draft: { text: 'Rascunho', variant: 'warning' },
  created: { text: 'Criado', variant: 'outline' },
  published: { text: 'Publicado', variant: 'success' },
  running: { text: 'Em andamento', variant: 'default' },
  finished: { text: 'Concluído', variant: 'neutral' },
  cancelled: { text: 'Encerrado', variant: 'neutral' },
};

/** On a plan that does not build its own, a training not published yet is one the operation is preparing. */
export const preparing: (typeof phaseLabel)[SipatPhase] = { text: 'Em preparação', variant: 'warning' };

/**
 * - Rascunho: just started, no days yet.
 * - Criada: the days are built, waiting to be published.
 * - Publicada: out for the participants, the week has not begun.
 * - Em andamento: the week is happening.
 * - Concluída: the week is over.
 */
export function sipatPhase(event: Pick<SipatEvent, 'status' | 'startsAt' | 'endsAt'>, days: number, now: Date = new Date()): SipatPhase {
  if (event.status === 'Cancelled') return 'cancelled';
  if (event.status === 'Draft') return days > 0 ? 'created' : 'draft';
  if (trainingEnded(event.endsAt, now)) return 'finished';
  return trainingStarted(event.startsAt, now) ? 'running' : 'published';
}

/** What the phase filter offers: the few states people look for. Concluído and Em andamento are still published. */
export type PhaseGroup = 'draft' | 'published' | 'cancelled';

export const phaseGroups: { value: PhaseGroup; text: string }[] = [
  { value: 'draft', text: 'Rascunho' },
  { value: 'published', text: 'Publicado' },
  { value: 'cancelled', text: 'Encerrado' },
];

export function phaseGroup(phase: SipatPhase): PhaseGroup {
  if (phase === 'draft' || phase === 'created') return 'draft';
  return phase === 'cancelled' ? 'cancelled' : 'published';
}
