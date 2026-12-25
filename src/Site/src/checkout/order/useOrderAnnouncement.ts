import { useEffect, useRef, type RefObject } from 'react';
import { stateOf } from './orderState';
import type { Order } from '../payment';

/**
 * Each new state of the order is announced by its heading, and one the buyer brought about is brought into view.
 * `acted` notes what the buyer did that moved the order on: the page answers a change of payment in its part (`payment`),
 * and the password at the top.
 */
export function useOrderAnnouncement(order: Order | null, heading: RefObject<HTMLHeadingElement | null>) {
  const payment = useRef<HTMLElement>(null);
  const acted = useRef<'payment' | 'password' | null>(null);

  const state = order && stateOf(order);
  useEffect(() => {
    if (!state) return;
    const by = acted.current;
    acted.current = null;
    // what the page noticed by itself does not take the field from whoever is typing the password
    if (!by && document.activeElement instanceof HTMLInputElement) return;
    const part = by === 'payment' ? payment.current : null;
    const title = part?.querySelector<HTMLElement>('h1, h2') ?? heading.current;
    title?.focus({ preventScroll: true });
    // glued to the edge of the screen, a title reads as cut
    if (!by || !title || title.getBoundingClientRect().top >= 24) return;
    if (part) part.scrollIntoView({ block: 'start' });
    else window.scrollTo({ top: 0 });
  }, [state, heading]);

  return { payment, acted };
}
