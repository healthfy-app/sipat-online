import type { ProgramApplication } from '@/api';
import { getErrorMessage } from '@/courseEditor/courseFormat';

export const overNote = 'Este treinamento já terminou, e os dias que alguém começou não mudam mais. Para atualizá-los, aumente a data limite.';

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
