import { useEffect, useState } from 'react';
import { paymentsState, type PaymentsState } from './payment';

/** How the buyer pays: the Pix, a card typed on the page of the gateway, or a boleto. */
export type Way = 'pix' | 'card' | 'boleto';

const words: Record<Way, string> = { pix: 'Pix', card: 'cartão de crédito', boleto: 'boleto' };

/** The ways the platform takes now, the ones that open the portal at once before the boleto. */
export const waysOf = (state: PaymentsState | null): Way[] =>
  (['pix', 'card', 'boleto'] as const).filter(way => state?.on && state[way]);

/** "Pix, cartão de crédito ou boleto". */
export function inWords(ways: Way[]): string {
  const said = ways.map(way => words[way]);
  return said.length < 2 ? said.join('') : `${said.slice(0, -1).join(', ')} ou ${said.at(-1)}`;
}

/** Asked once for the whole visit, unless it fails: the home page names the ways to pay in more than one place. */
let asked: Promise<PaymentsState> | null = null;

/**
 * Whether a company can pay by boleto, for the pages that only tell it. The operation turns it on and off, and the
 * pages follow by themselves.
 */
export function useBoleto(): boolean {
  const [taken, setTaken] = useState(false);
  useEffect(() => {
    let current = true;
    asked ??= paymentsState();
    asked.then(
      state => { if (current) setTaken(state.on && state.boleto); },
      // the next page that needs it asks again
      () => { asked = null; });
    return () => { current = false; };
  }, []);
  return taken;
}
