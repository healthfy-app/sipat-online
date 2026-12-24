import { useEffect, useRef, useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';

export type Step = 1 | 2 | 3;

/** What a history entry of the checkout says: its step, who wrote it and the steps of the entries under it. */
interface Mark { step: Step; visit: string; trail: Step[] }

/**
 * The entry as this visit reads it. One marked by another loading of the page (a reload, or coming back after paying)
 * shows step 1, since nothing typed survives, and so does every entry under it.
 */
function readMark(state: unknown, visit: string): { step: Step; trail: Step[] } {
  const mark = state as Mark | null | undefined;
  if (mark?.visit === visit) return mark;
  return { step: 1, trail: (mark?.trail ?? []).map(() => 1) };
}

/** The entry the browser is at now, which after its "back" is not yet the one the screen was drawn from. */
const current = (visit: string) => readMark((window.history.state as { usr?: unknown } | null)?.usr, visit);

/**
 * The step of the checkout, noted in the browser's history, so that its "back" goes to the step before instead of leaving
 * the purchase with everything typed. Nothing typed goes into the history.
 */
export function useCheckoutSteps() {
  const location = useLocation();
  const navigate = useNavigate();
  const [visit] = useState(() => Math.random().toString(36).slice(2));
  // once the purchase is taken the payment stays on screen, whatever the history says on the way out
  const [leaving, setLeaving] = useState(false);
  const step: Step = leaving ? 3 : readMark(location.state, visit).step;
  // which way the step came in, for the side it slides from
  const [shown, setShown] = useState({ step, forward: true });
  if (shown.step !== step) setShown({ step, forward: step > shown.step });

  const go = (next: Step) => {
    if (leaving) return;
    const here = current(visit);
    if (next === here.step) return;
    // back to a step that is under this one: the browser walks there
    const under = here.trail.lastIndexOf(next);
    if (next < here.step && under >= 0) { void navigate(under - here.trail.length); return; }
    const trail = next > here.step ? [...here.trail, here.step] : here.trail;
    const mark: Mark = { step: next, visit, trail };
    // the address stays, with the ticket of a link that is in it
    void navigate({ search: window.location.search, hash: window.location.hash }, { state: mark, replace: next < here.step });
  };

  // what is left to do if the screen goes before the order's page arrives, or once it has
  const drawn = useRef(false);
  const stop = useRef<() => void>(undefined);
  useEffect(() => {
    drawn.current = true;
    return () => { drawn.current = false; stop.current?.(); };
  }, []);
  /**
   * Leaves the checkout for good, to the page of what was bought: the entries of the steps go first, so that "back" from
   * there stops once in the checkout and then leaves it.
   */
  const finish = (to: string) => {
    setLeaving(true);
    const { trail } = current(visit);
    stop.current?.();
    const out = () => void navigate(to);
    if (!drawn.current) {
      if (!trail.length) { out(); return; }
      window.addEventListener('popstate', out, { once: true });
    } else {
      // while the page of the order is on its way, the browser's "back" leads to it again
      window.addEventListener('popstate', out);
      stop.current = () => window.removeEventListener('popstate', out);
    }
    if (trail.length) void navigate(-trail.length); else out();
  };

  return { step, forward: shown.step === step ? shown.forward : step > shown.step, go, finish };
}
