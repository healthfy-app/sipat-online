import { useCallback, useEffect, useRef, useState } from 'react';
import type { Said } from '../Answer';
import { isShut } from '../Door';
import { isHeld, stateOf, waitingFor } from './orderState';
import { OrderError, readOrder, type Order } from '../payment';
import { forgetTicket, takeTicketFromAddress, ticket } from '../ticket';

/** What the buyer is told when they asked whether it is paid and it is not yet. */
const notYet = (method: Order['method']) => method === 'Boleto'
  ? 'O banco ainda não confirmou. O boleto leva até 3 dias úteis para compensar, e a gente avisa por e-mail.'
  : method === 'Card' ? 'O pagamento ainda não apareceu. O Asaas pode levar alguns minutos para aprovar o cartão; esta página avisa sozinha.'
    : 'O pagamento ainda não apareceu. O Pix costuma levar alguns segundos; esta página avisa sozinha.';

/** The order of the ticket this device holds, asked when the page arrives and again while something is still to happen. */
export function useOrder() {
  const [order, setOrder] = useState<Order | null>(null);
  const [missing, setMissing] = useState(() => ticket() === null);
  const [said, setSaid] = useState<Said | null>(null);
  const seen = useRef<Order | null>(null);

  const show = useCallback((next: Order) => {
    seen.current = next;
    // paid and with its portal open, there is nothing left to come back to; a renewal kept out still waits for the operation
    if ((next.status === 'Active' || (next.renewal && next.status === 'Paid')) && (next.renewal ? !isHeld(next) : !isShut(next))) forgetTicket();
    setOrder(next);
  }, []);

  /** `check` has the server ask the gateway; `asked` is the person pressing "Já paguei", who is told what came of it. */
  const load = useCallback(async (check: boolean, asked = check) => {
    const mine = ticket();
    if (!mine) return;
    const before = seen.current;
    /** A round that began before the buyer did something brings the order as it was. */
    const isLate = () => ticket() !== mine || (!asked && seen.current !== before);
    try {
      // with the gateway away, what the server itself knows still tells a round nobody asked for
      const next = await readOrder(mine, check).catch(refusal => (check && !asked ? readOrder(mine) : Promise.reject(refusal)));
      if (isLate()) return;
      show(next);
      setMissing(false);
      if (asked && next.status === 'Pending') setSaid({ calm: true, text: notYet(next.method) });
      // what the buyer was told stays until the order changes, however many times the page looks by itself
      else if (asked || !before || stateOf(before) !== stateOf(next)) setSaid(null);
    } catch (refusal) {
      if (isLate()) return;
      if (refusal instanceof OrderError && refusal.code === 'order.not_found') { forgetTicket(); setMissing(true); }
      // a round that fails while waiting is followed by another one: only what the person asked for says so
      else if (asked || !seen.current) setSaid(refusal instanceof Error ? { text: refusal.message } : null);
    }
  }, [show]);

  useEffect(() => {
    document.title = 'Seu pedido · SIPAT Online';
    void load(false);
    // the link of the e-mail, opened over this same page
    const arrived = () => { takeTicketFromAddress(); void load(false); };
    window.addEventListener('hashchange', arrived);
    return () => window.removeEventListener('hashchange', arrived);
  }, [load]);

  const { waiting, pace } = waitingFor(order);
  useEffect(() => {
    if (!waiting) return;
    // the gateway tells the server when it is paid
    const again = () => { if (!document.hidden) void load(false, false); };
    const timer = window.setInterval(again, pace);
    document.addEventListener('visibilitychange', again);
    return () => { window.clearInterval(timer); document.removeEventListener('visibilitychange', again); };
  }, [waiting, pace, load]);

  return { order, missing, said, setSaid, load, show, seen };
}
