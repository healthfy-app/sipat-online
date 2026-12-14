import { ArrowRight, LoaderCircle, MessageCircle } from 'lucide-react';
import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { button, stepTitle } from '../components/ui';
import { whatsapp } from '../lib/contact';
import type { Said } from './Answer';
import { CheckoutHeader } from './CheckoutHeader';
import { CreateAccess, passwordField } from './CreateAccess';
import { Done } from './Done';
import { Door, isShut } from './Door';
import { OrderReceipt } from './OrderReceipt';
import { OrderError, paymentsState, readOrder, type Order, type PaymentsState } from './payment';
import { PaymentPending } from './PaymentPending';
import { forgetTicket, takeTicketFromAddress, ticket } from './ticket';

/** How often the page asks whether something changed: a Pix enters in seconds, the bank takes days and the operation, minutes. */
const soon = 5_000;
const later = 30_000;

/**
 * An order, from the payment to the portal. It opens by the ticket this device holds, after the checkout or from the
 * e-mail. With a boleto the portal does not wait for the payment, so the two are parts of the page, one under the other:
 * what is news comes first.
 */
export default function OrderPage() {
  const [order, setOrder] = useState<Order | null>(null);
  const [missing, setMissing] = useState(() => ticket() === null);
  const [said, setSaid] = useState<Said | null>(null);
  const [payments, setPayments] = useState<PaymentsState | null>(null);
  const heading = useRef<HTMLHeadingElement>(null);
  const seen = useRef<Order | null>(null);
  /** The buyer did something that moves the page on: its new first part is brought into view. */
  const moved = useRef(false);

  const show = useCallback((next: Order) => {
    seen.current = next;
    // paid and with its portal open, there is nothing left to come back to
    if (next.status === 'Active' && !isShut(next)) forgetTicket();
    setOrder(next);
  }, []);

  /** `check` has the server ask the gateway; `asked` is the person pressing "Já paguei", who is told what came of it. */
  const load = useCallback(async (check: boolean, asked = check) => {
    const mine = ticket();
    if (!mine) return;
    try {
      // with the gateway away, what the server itself knows still tells a round nobody asked for
      const next = await readOrder(mine, check).catch(refusal => (check && !asked ? readOrder(mine) : Promise.reject(refusal)));
      show(next);
      setMissing(false);
      setSaid(!asked || next.status !== 'Pending' ? null : { calm: true, text: next.method === 'Boleto'
        ? 'O banco ainda não confirmou. O boleto leva até 3 dias úteis para compensar, e a gente avisa por e-mail.'
        : 'O pagamento ainda não apareceu. O Pix costuma levar alguns segundos; esta página avisa sozinha.' });
    } catch (refusal) {
      if (refusal instanceof OrderError && refusal.code === 'order.not_found') { forgetTicket(); setMissing(true); }
      // a round that fails while waiting is followed by another one: only what the person asked for says so
      else if (asked || !seen.current) setSaid(refusal instanceof Error ? { text: refusal.message } : null);
    }
  }, [show]);

  useEffect(() => {
    document.title = 'Seu pedido · SIPAT Online';
    void paymentsState().then(setPayments);
    void load(false);
    // the link of the e-mail, opened over this same page
    const arrived = () => { takeTicketFromAddress(); void load(false); };
    window.addEventListener('hashchange', arrived);
    return () => window.removeEventListener('hashchange', arrived);
  }, [load]);

  /** A card was sent from its own page and the bank's answer has not come back. */
  const confirming = order?.confirming ?? false;
  const shut = order !== null && isShut(order);
  const waiting = order?.status === 'Pending' || shut;
  const pace = confirming || (order?.status === 'Pending' && order.method === 'Pix') ? soon : later;
  useEffect(() => {
    if (!waiting) return;
    // a Pix tells the server when it is paid; a card whose answer did not come is asked of the gateway itself
    const again = () => { if (!document.hidden) void load(confirming, false); };
    const timer = window.setInterval(again, pace);
    document.addEventListener('visibilitychange', again);
    return () => { window.clearInterval(timer); document.removeEventListener('visibilitychange', again); };
  }, [waiting, confirming, pace, load]);

  // each new state is announced by its heading; what the buyer did at the foot of the page is answered at its top
  const state = order && [order.status, order.entry, order.opened, order.method, order.confirming].join();
  useEffect(() => {
    if (!state) return;
    heading.current?.focus({ preventScroll: true });
    if (moved.current && heading.current && heading.current.getBoundingClientRect().top < 0) window.scrollTo({ top: 0 });
    moved.current = false;
  }, [state]);

  const created = (next: Order) => { moved.current = true; show(next); };
  const pays = order?.status === 'Pending';
  const opened = order !== null && order.opened && !shut;
  const creates = order !== null && !order.opened && !shut && (order.status === 'Paid' || (pays && order.entry !== 'None'));
  /** Only the first part has the page's heading. */
  const first = (is: boolean) => (is ? heading : undefined);

  return (
    <div className="min-h-dvh bg-canvas">
      <CheckoutHeader test={(payments?.test ?? false) && order?.method !== 'Boleto'} />
      <div className="mx-auto grid max-w-[1180px] items-start gap-6 px-5 pt-8 pb-16 sm:px-8 sm:pt-10 lg:grid-cols-[minmax(0,1fr)_360px]">
        <main className="flex min-w-0 flex-col gap-6">
          {missing ? <Part><Missing /></Part> : !order || (order.method === 'Card' && pays && !payments) ? (
            <Part>
              <div className="flex min-h-[260px] flex-col items-center justify-center gap-4 text-center" role="status">
                {said ? <><p className="text-base text-muted">{said.text}</p><button type="button" onClick={() => { setSaid(null); void load(false); }} className={button('outline', 'sm')}>Tentar de novo</button></>
                  : <><LoaderCircle aria-hidden="true" className="size-9 text-brand motion-safe:animate-spin" /><p className="text-xl font-extrabold">Abrindo o seu pedido…</p></>}
              </div>
            </Part>
          ) : order.status === 'Refunded' ? <Part><Refunded number={order.number} /></Part> : <>
            {shut && <Part><Door order={order} heading={heading} /></Part>}
            {opened && <Part><Done order={order} heading={heading} /></Part>}
            {pays && (
              <Part>
                <PaymentPending order={order} payments={payments} said={said} heading={first(!order.opened && !shut)} onSay={setSaid} onOrder={show}
                  onCheck={() => load(true)} onAccess={creates ? toAccess : undefined} />
              </Part>
            )}
            {creates && <Part><CreateAccess order={order} onCreated={created} heading={first(!pays)} /></Part>}
          </>}
        </main>
        {order && <OrderReceipt order={order} />}
      </div>
    </div>
  );
}

/** A part of the page, with one matter of its own. */
function Part({ children }: { children: ReactNode }) {
  return <section className="flex min-w-0 flex-col gap-7 rounded-[28px] bg-surface p-6 sm:p-9">{children}</section>;
}

/** From the boleto to the password, which is under it: the field in the middle of the screen, ready to be typed in. */
function toAccess() {
  const field = document.getElementById(passwordField);
  field?.scrollIntoView({ block: 'center', behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' });
  field?.focus({ preventScroll: true });
}

function Missing() {
  return (
    <div className="flex flex-col items-start gap-5">
      <div>
        <h1 className={stepTitle}>Nenhum pedido aberto aqui</h1>
        <p className="mt-1.5 text-base leading-relaxed text-muted">Se você já fez o pedido, abra o link que mandamos por e-mail. Se o portal já foi criado, entre pelo endereço da empresa.</p>
      </div>
      <div className="flex flex-wrap gap-3">
        <Link to="/contratar" className={button('signal')}>Contratar <ArrowRight aria-hidden="true" className="size-[18px]" /></Link>
        <a href={whatsapp('Oi, fiz um pedido no site e preciso de ajuda.')} target="_blank" rel="noopener noreferrer" className={button('outline')}><MessageCircle aria-hidden="true" className="size-[18px]" />Falar com a gente</a>
      </div>
    </div>
  );
}

function Refunded({ number }: { number: string }) {
  return (
    <div className="flex flex-col items-start gap-5">
      <div>
        <h1 className={stepTitle}>Pagamento devolvido</h1>
        <p className="mt-1.5 text-base leading-relaxed text-muted">O pagamento do pedido {number} foi devolvido. Ficou alguma dúvida? Fale com a gente.</p>
      </div>
      <a href={whatsapp(`Oi, preciso de ajuda com o pedido ${number}.`)} target="_blank" rel="noopener noreferrer" className={button('outline')}><MessageCircle aria-hidden="true" className="size-[18px]" />Falar com a gente</a>
    </div>
  );
}
