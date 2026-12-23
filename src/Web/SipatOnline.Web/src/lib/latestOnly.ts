/**
 * Only the last question counts: an answer asked for before another one was, or before a change, is older than what is
 * already on the screen. `ask` says, when the answer arrives, whether it still counts.
 */
export function latestOnly() {
  let asked = 0;
  return {
    ask: () => { const turn = ++asked; return () => turn === asked; },
    /** Whatever is on its way no longer counts. */
    forget: () => { asked++; },
  };
}
