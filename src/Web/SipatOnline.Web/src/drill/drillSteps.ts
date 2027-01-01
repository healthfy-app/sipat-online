/**
 * A step of the way from a number to what is in it: its kind, by the name the address gives it, and what it is about
 * when the kind does not say it all ("pendentes"; "pessoa" and whose id).
 */
export interface DrillStep { kind: string; about?: string }

/** The word of the address for what is open beside the page: the steps, one after the other ("pendentes.pessoa_8f3c…"). */
const word = 'detalhe';

export const stepsOf = (params: URLSearchParams): DrillStep[] => (params.get(word) ?? '').split('.').filter(Boolean).map(step => {
  const cut = step.indexOf('_');
  return cut < 0 ? { kind: step } : { kind: step.slice(0, cut), about: step.slice(cut + 1) };
});

/** The same address with these steps open, and with everything else it says. */
export function withSteps(params: URLSearchParams, steps: readonly DrillStep[]): URLSearchParams {
  const next = new URLSearchParams(params);
  next.delete(word);
  if (steps.length > 0) next.set(word, steps.map(({ kind, about }) => (about === undefined ? kind : `${kind}_${about}`)).join('.'));
  return next;
}
