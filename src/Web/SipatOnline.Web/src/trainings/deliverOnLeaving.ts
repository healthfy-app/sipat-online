import type { ProgramApplication } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';

/**
 * What the training's page says to the editor it opens: something saved there has not got to the participants yet, so the
 * editor delivers when it closes even if nothing is changed in it.
 */
export const cameUndelivered = (state: unknown): boolean => (state as { undelivered?: boolean } | null)?.undelivered === true;

export const overNote = 'Este treinamento já terminou, e os dias que alguém começou não mudam mais. Para atualizá-los, aumente a data limite.';

/** Said when the page was left with the browser's own back, where there is nothing left to ask. */
export const notDelivered = (problem: string): string => `As alterações estão salvas, mas não chegaram aos participantes: ${problem}`;

/** A published training is delivered when its editor closes. Answers whether it can close: on a failure the person decides. */
export async function deliverOnLeaving(deliver: () => Promise<ProgramApplication>): Promise<boolean> {
  let problem: string;
  try {
    if (!(await deliver()).over) return true;
    problem = overNote;
  } catch (failure) {
    problem = getErrorMessage(failure);
  }
  return window.confirm(`As alterações estão salvas, mas não chegaram aos participantes: ${problem} Sair do editor mesmo assim?`);
}
