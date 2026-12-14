import { LoaderCircle, QrCode, ReceiptText } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Confirming } from '../checkout/Confirming';
import { OrderReceipt } from '../checkout/OrderReceipt';
import { chargeBy, OrderError, payByCard, paymentsState, readOrder, type Order, type PaymentsState } from '../checkout/payment';
import { homeLink, PurchaseBar } from '../checkout/PurchaseBar';
import { backToOrder, forgetTicket, takeTicketFromAddress, ticket } from '../checkout/ticket';
import { Logo } from '../components/Logo';
import { button } from '../components/ui';
import { CardClosed } from './CardClosed';
import { CardForm } from './CardForm';
import type { Instead } from './instead';
import { tokenOf, type TypedCard } from './picpay';

/** How often the page asks whether a card that was sent has been charged. */
const every = 5_000;

const closedNow = 'O pagamento com cartão não está disponível agora. Pague com Pix ou fale com a gente no WhatsApp.';
const closedToBoleto = 'O pagamento com cartão não está disponível agora. O seu boleto continua valendo.';
const boletoGone = 'O seu boleto foi cancelado para a compra não ser paga duas vezes. Tente o cartão de novo ou pague com Pix.';
const unconfirmed = 'O pagamento com o cartão não foi confirmado. Tente de novo ou pague com Pix. Se a cobrança aparecer na fatura, fale com a gente no WhatsApp.';

/**
 * Where the order is paid with a card. The page opens by the ticket this device holds, as the order's own page does, and
 * has one thing to do: an order that is not waiting to be paid, or that is not there, goes back to the order's page.
 * The card is handed to PicPay by this browser (picpay.ts); what the site's server gets is the token PicPay gave for it.
 */
export function CardPage() {
  const [order, setOrder] = useState<Order | null>(null);
  const [payments, setPayments] = useState<PaymentsState | null>(null);
  const [error, setError] = useState<string | null>(null);
  /** Why this order takes no card any more, when it is so. */
  const [closed, setClosed] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const heading = useRef<HTMLHeadingElement>(null);

  /** What an answer about the order means here: only one still to be paid has anything to do with a card. */
  const show = useCallback((next: Order) => {
    if (next.status === 'Pending') setOrder(next);
    else backToOrder(next.ticket);
  }, []);

  const gone = useCallback(() => { forgetTicket(); backToOrder(); }, []);

  const load = useCallback(async () => {
    const mine = ticket();
    if (!mine) { backToOrder(); return; }
    setError(null);
    try {
      const [state, next] = await Promise.all([paymentsState(), readOrder(mine)]);
      setPayments(state);
      show(next);
    } catch (refusal) {
      if (refusal instanceof OrderError && refusal.code === 'order.not_found') gone();
      else setError(refusal instanceof Error && refusal.message ? refusal.message : 'Não foi possível abrir o pedido agora.');
    }
  }, [show, gone]);

  useEffect(() => {
    void load();
    // a link to another order, opened over this same page
    const arrived = () => { takeTicketFromAddress(); void load(); };
    window.addEventListener('hashchange', arrived);
    return () => window.removeEventListener('hashchange', arrived);
  }, [load]);

  // A card that was sent and has no answer yet: the gateway itself is asked, until it says paid or the wait is over.
  const waiting = order?.confirming ? order.ticket : null;
  useEffect(() => {
    if (!waiting) return;
    const ask = async () => {
      if (document.hidden) return;
      try {
        // with the gateway away, what the server itself knows still tells when the wait is over
        const next = await readOrder(waiting, true).catch(() => readOrder(waiting));
        if (next.status === 'Pending' && !next.confirming) setNotice(unconfirmed);
        show(next);
      } catch (refusal) {
        // a round that fails is followed by another one; an order that is gone is not
        if (refusal instanceof OrderError && refusal.code === 'order.not_found') gone();
      }
    };
    const timer = window.setInterval(() => void ask(), every);
    const back = () => void ask();
    document.addEventListener('visibilitychange', back);
    return () => { window.clearInterval(timer); document.removeEventListener('visibilitychange', back); };
  }, [waiting, show, gone]);

  const view = !order || !payments ? 'opening' : order.confirming ? 'confirming' : closed !== null || !payments.card ? 'closed' : 'form';
  useEffect(() => { heading.current?.focus({ preventScroll: true }); }, [view]);

  /** The boleto the buyer came from is good until a card is sent: going back to it changes nothing. */
  const boleto = order?.method === 'Boleto' && order.boleto?.over === false;

  const pay = async (card: TypedCard) => {
    if (!order || !payments?.card) return;
    setNotice(null);
    const token = await tokenOf(payments.card, card, payments.test);
    try {
      const next = await payByCard(order.ticket, token);
      // neither refused, nor paid, nor waiting for the bank: nothing the server says today, and not a payment
      if (next.status === 'Pending' && !next.confirming) throw new OrderError('order.card.unconfirmed', unconfirmed);
      show(next);
    } catch (refusal) {
      if (!(refusal instanceof OrderError)) throw refusal;
      if (refusal.code === 'order.not_found') gone();
      else if (refusal.code === 'order.card.off' || refusal.code === 'order.card.spent') setClosed(refusal.message);
      else {
        // the boleto is cancelled before the card is tried: what the page offers instead of the card follows the order
        if (boleto) {
          await readOrder(order.ticket).then(next => {
            if (next.status === 'Pending' && !(next.method === 'Boleto' && next.boleto?.over === false)) setNotice(boletoGone);
            show(next);
          }, () => { /* the order's own page reads it again */ });
        }
        throw refusal;
      }
    }
  };

  const pix = async () => {
    if (!order) return;
    const next = await chargeBy(order.ticket, 'pix');
    // a card already sent may still be charged: the server gives no Pix meanwhile, and the page waits with it
    if (next.status === 'Pending' && next.confirming) setOrder(next);
    else backToOrder(next.ticket);
  };
  const instead: Instead = boleto
    ? { icon: ReceiptText, go: 'Voltar para o boleto', going: 'Voltando…', act: async () => backToOrder(order.ticket) }
    : { icon: QrCode, go: 'Pagar com Pix', going: 'Gerando o Pix…', act: pix };

  return (
    <div className="min-h-dvh bg-canvas">
      <PurchaseBar test={payments?.test ?? false} home={<a href="/" aria-label="SIPAT Online, voltar para o início" className={homeLink}><Logo /></a>} />
      <div className="mx-auto grid max-w-[1180px] items-start gap-6 px-5 pt-8 pb-16 sm:px-8 sm:pt-10 lg:grid-cols-[minmax(0,1fr)_360px]">
        <main className="flex min-w-0 flex-col gap-7 rounded-[28px] bg-surface p-6 sm:p-9">
          {!order || !payments ? (
            <div className="flex min-h-[260px] flex-col items-center justify-center gap-4 text-center" role="status">
              {error ? <><p className="text-base text-muted">{error}</p><button type="button" onClick={() => void load()} className={button('outline', 'sm')}>Tentar de novo</button></>
                : <><LoaderCircle aria-hidden="true" className="size-9 text-brand motion-safe:animate-spin" /><p className="text-xl font-extrabold">Abrindo o seu pedido…</p></>}
            </div>
          ) : order.confirming ? <Confirming heading={heading} />
            : closed !== null || !payments.card ? <CardClosed message={closed ?? (boleto ? closedToBoleto : closedNow)} number={order.number} heading={heading} instead={instead} />
              : <CardForm purchase={order} test={payments.test} notice={notice} heading={heading} onPay={pay} instead={instead} />}
        </main>
        {order && <OrderReceipt order={order} />}
      </div>
    </div>
  );
}
