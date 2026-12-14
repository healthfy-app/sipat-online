import { useState, type RefObject } from 'react';
import type { Said } from './Answer';
import { BoletoPending } from './BoletoPending';
import { CardPending } from './CardPending';
import { Charging } from './Charging';
import { Confirming } from './Confirming';
import { chargeBy, readOrder, type Order, type PaymentsState } from './payment';
import { openCardPage } from './ticket';
import { waysOf, type Way } from './ways';

/** What is left to pay of an order, by the way the buyer chose, and the change to another. */
export function PaymentPending({ order, payments, said, onSay, onOrder, onCheck, onAccess, heading }: {
  order: Order; payments: PaymentsState | null; said: Said | null; onSay: (said: Said | null) => void;
  onOrder: (order: Order) => void; onCheck: () => Promise<void>; onAccess?: () => void; heading?: RefObject<HTMLHeadingElement | null>;
}) {
  const [busy, setBusy] = useState<Way | 'check' | null>(null);
  const ways = waysOf(payments);

  const act = async (what: Way | 'check', work: () => Promise<void>) => {
    setBusy(what);
    onSay(null);
    try { await work(); } catch (refusal) { onSay(refusal instanceof Error ? { text: refusal.message } : null); } finally { setBusy(null); }
  };
  const check = () => void act('check', onCheck);
  /** Another charge for the order; a card has a page of its own, loaded whole. */
  const pay = (way: Way) => {
    if (way === 'card') openCardPage(order.ticket);
    else void act(way, async () => {
      const next = await chargeBy(order.ticket, way).catch(async refusal => {
        // a boleto is cancelled before what takes its place is made: refused only then, the page stops offering it
        if (order.boleto) await readOrder(order.ticket).then(onOrder, () => { /* the page's next round reads it again */ });
        throw refusal;
      });
      onOrder(next);
      if (next.status === 'Pending' && !next.confirming && next.pixCode && next.pixCode === order.pixCode) onSay({ text: 'Este código ainda vale: pode pagar com ele.', calm: true });
    });
  };

  if (order.confirming) return <Confirming heading={heading} />;
  if (order.method === 'Boleto') {
    return <BoletoPending key={order.boleto?.line} order={order} ways={ways} busy={busy} said={said} heading={heading} onCheck={check} onWay={pay} onAccess={onAccess} />;
  }
  // the buyer chose the card and has not typed one that paid
  if (order.method === 'Card' && !order.pixCode) {
    return <CardPending ways={ways} busy={busy === 'check' ? null : busy} said={said} heading={heading} onWay={pay} />;
  }
  return <Charging key={order.pixCode} order={order} ways={ways} busy={busy !== null} said={said} heading={heading} onCheck={check} onRenew={() => pay('pix')} onWay={pay} />;
}
