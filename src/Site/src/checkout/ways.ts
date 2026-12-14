import { useEffect, useState } from 'react';
import { paymentsState, type PaymentsState } from './payment';

/** How the buyer pays: the Pix, a card typed on its own page, or a boleto. */
export type Way = 'pix' | 'card' | 'boleto';

const words: Record<Way, string> = { pix: 'Pix', card: 'cartão de crédito', boleto: 'boleto' };

/** The ways the platform takes now, the ones that open the portal at once before the boleto. */
export const waysOf = (state: PaymentsState | null): Way[] =>
  (['pix', 'card', 'boleto'] as const).filter(way => state?.on && (way === 'card' ? state.card : state[way]));

/** "Pix, cartão de crédito ou boleto". */
export function inWords(ways: Way[]): string {
  const said = ways.map(way => words[way]);
  return said.length < 2 ? said.join('') : `${said.slice(0, -1).join(', ')} ou ${said.at(-1)}`;
}

/** Asked once for the whole visit: the home page names the ways to pay in more than one place. */
let asked: Promise<PaymentsState> | null = null;

/**
 * Whether a company can pay by boleto, for the pages that only tell it. It has an account of its own at the gateway, and
 * the pages start to say so by themselves the day the operation turns it on.
 */
export function useBoleto(): boolean {
  const [taken, setTaken] = useState(false);
  useEffect(() => {
    let current = true;
    asked ??= paymentsState();
    void asked.then(state => { if (current) setTaken(state.on && state.boleto); });
    return () => { current = false; };
  }, []);
  return taken;
}
