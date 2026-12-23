import { useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';

export type Step = 1 | 2 | 3;

/**
 * The step of the checkout, noted in the browser's history, so that its "back" goes to the step before instead of leaving
 * the purchase with everything typed. Nothing typed goes into the history: after a reload the purchase starts at step 1.
 */
export function useCheckoutSteps() {
  const location = useLocation();
  const navigate = useNavigate();
  const [reached, setReached] = useState<Step>(1);
  const noted = (location.state as { step?: Step } | null)?.step ?? 1;
  const step = Math.min(noted, reached) as Step;
  // which way the step came in, for the side it slides from
  const [shown, setShown] = useState({ step, forward: true });
  if (shown.step !== step) setShown({ step, forward: step > shown.step });

  const go = (next: Step) => {
    if (next < step) { void navigate(next - step); return; }
    if (next > reached) setReached(next);
    // the address stays, with the ticket of a link that is in it
    void navigate({ search: location.search, hash: location.hash }, { state: { step: next } });
  };

  return { step, forward: shown.step === step ? shown.forward : step > shown.step, go };
}
