import { useEffect, useRef, type RefObject } from 'react';
import type { Step } from './useCheckoutSteps';

/**
 * What happens as the checkout arrives at a step. `check` sends back whoever reached it without what comes before; it is
 * asked once at each arrival, with what was typed up to then.
 */
export function useStepArrival(step: Step, heading: RefObject<HTMLHeadingElement | null>, panel: RefObject<HTMLElement | null>, check: (step: Step) => void) {
  const firstStep = useRef(true);
  const arrived = useRef(check);
  arrived.current = check;

  // the page arrives once: its title
  useEffect(() => {
    document.title = 'Contratar · SIPAT Online';
  }, []);

  // Each new step is announced by its heading, and brought into view on a phone where the form starts above the screen.
  useEffect(() => {
    if (firstStep.current) { firstStep.current = false; return; }
    heading.current?.focus({ preventScroll: true });
    if (panel.current && panel.current.getBoundingClientRect().top < 0) panel.current.scrollIntoView({ block: 'start' });
  }, [step, heading, panel]);

  // the page of the order is fetched before it is needed: paying leads straight to it
  useEffect(() => {
    if (step === 3) void import('./order/OrderPage').catch(() => undefined);
  }, [step]);

  // the browser's "forward" reaches a step without the checks of the ones before
  useEffect(() => { arrived.current(step); }, [step]);
}
