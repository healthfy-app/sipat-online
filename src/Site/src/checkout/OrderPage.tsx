import { ArrowRight, LoaderCircle, MessageCircle } from 'lucide-react';
import { useCallback, useEffect, useRef, useState, type ReactNode, type Ref } from 'react';
import { Link } from 'react-router-dom';
import { button, stepTitle } from '../components/ui';
import { whatsapp } from '../lib/contact';
import type { Said } from './Answer';
import { CheckoutHeader } from './CheckoutHeader';
import { CreateAccess, passwordField } from './CreateAccess';
import { Done } from './Done';
import { Renewed } from './Renewed';
import { Door, isShut } from './Door';
import { OrderReceipt } from './OrderReceipt';
import { OrderError, readOrder, type Order } from './payment';
import { PaymentPending } from './PaymentPending';
import { PaymentsUnreachable } from './PaymentsUnreachable';
import { forgetTicket, takeTicketFromAddress, ticket } from './ticket';
import { Title } from './Title';
import { usePayments } from './usePayments';

/** How often the page asks whether something changed: a Pix or a card enters in seconds, the bank takes days and the operation, minutes. */
const soon = 5_000;
const later = 30_000;

/** What the page says of an order: while it is the same, what the buyer was told holds; when it changes, a heading says so. */
const stateOf = (order: Order) =>
  [order.status, order.entry, order.opened, order.renewal, order.renewedUntil, order.method, order.pageUrl, order.pixCode, order.boleto?.line, order.boleto?.over].join();

/** What a renewal the operation kept out says, before and after the payment: paying does not open it, the operation does. */
const heldRenewal = 'A nossa equipe ainda não liberou a renovação. Assim que liberar, a sua SIPAT abre de novo.';

/** A renewal the operation kept out: the server keeps the company closed, paid or not, until the operation lets it in. */
const isHeld = (order: Order) => order.renewal && order.entry === 'Blocked';

/** An order with nothing to pay it with: what the page offers comes from the ways there are. */
const asksForAWay = (order: Order) => order.status === 'Pending' && ((order.method === 'Card' && !order.pageUrl) || (order.method === 'Boleto' && (order.boleto?.over ?? true)));

/**
 * An order, from the payment to the portal. It opens by the ticket this device holds, after the checkout or from the
 * e-mail. With a boleto the portal does not wait for the payment, so the two are parts of the page, one under the other:
 * what is news comes first.
 */
export default function OrderPage() {
  const [order, setOrder] = useState<Order | null>(null);
  const [missing, setMissing] = useState(() => ticket() === null);
  const [said, setSaid] = useState<Said | null>(null);
  const { payments, unreachable, retry: askPayments } = usePayments();
  const heading = useRef<HTMLHeadingElement>(null);
  const seen = useRef<Order | null>(null);
  const payment = useRef<HTMLElement>(null);
  /** What the buyer did that moved the order on: the page answers a change of payment in its part, and the password at the top. */
  const acted = useRef<'payment' | 'password' | null>(null);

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
      if (asked && next.status === 'Pending') {
        setSaid({ calm: true, text: next.method === 'Boleto'
          ? 'O banco ainda não confirmou. O boleto leva até 3 dias úteis para compensar, e a gente avisa por e-mail.'
          : next.method === 'Card' ? 'O pagamento ainda não apareceu. O Asaas pode levar alguns minutos para aprovar o cartão; esta página avisa sozinha.'
            : 'O pagamento ainda não apareceu. O Pix costuma levar alguns segundos; esta página avisa sozinha.' });
      // what the buyer was told stays until the order changes, however many times the page looks by itself
      } else if (asked || !before || stateOf(before) !== stateOf(next)) setSaid(null);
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

  // a renewal has no portal to wait for: the company is there, and what it waits for is the payment
  const shut = order !== null && !order.renewal && isShut(order);
  // a renewal kept out is told when the operation lets it in, paid or not
  const held = order !== null && isHeld(order);
  const waiting = order?.status === 'Pending' || shut || held;
  const pace = order?.status === 'Pending' && order.method !== 'Boleto' ? soon : later;
  useEffect(() => {
    if (!waiting) return;
    // the gateway tells the server when it is paid
    const again = () => { if (!document.hidden) void load(false, false); };
    const timer = window.setInterval(again, pace);
    document.addEventListener('visibilitychange', again);
    return () => { window.clearInterval(timer); document.removeEventListener('visibilitychange', again); };
  }, [waiting, pace, load]);

  // each new state is announced by its heading, and one the buyer brought about is brought into view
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
  }, [state]);

  const answer = (by: 'payment' | 'password') => (next: Order) => {
    if (!seen.current || stateOf(seen.current) !== stateOf(next)) acted.current = by;
    show(next);
  };
  const pays = order?.status === 'Pending';
  const opened = order !== null && !order.renewal && order.opened && !shut;
  const renewed = order !== null && order.renewal && !held && (order.status === 'Paid' || order.status === 'Active' || order.entry === 'Allowed');
  const creates = order !== null && !order.renewal && !order.opened && !shut && (order.status === 'Paid' || (pays && order.entry !== 'None'));
  /** Only the first part has the page's heading. */
  const first = (is: boolean) => (is ? heading : undefined);

  return (
    <div className="min-h-dvh bg-canvas">
      <CheckoutHeader test={payments?.test ?? false} />
      <div className="mx-auto grid max-w-[1180px] items-start gap-6 px-5 pt-8 pb-16 sm:px-8 sm:pt-10 lg:grid-cols-[minmax(0,1fr)_360px]">
        <main className="flex min-w-0 flex-col gap-6">
          {missing ? <Part><Missing /></Part> : order && asksForAWay(order) && !payments && unreachable ? <Part><PaymentsUnreachable onRetry={askPayments} /></Part> : !order || (asksForAWay(order) && !payments) ? (
            <Part>
              <div className="flex min-h-[260px] flex-col items-center justify-center gap-4 text-center" role="status">
                {said ? <><p className="text-base text-muted">{said.text}</p><button type="button" onClick={() => { setSaid(null); void load(false); }} className={button('outline', 'sm')}>Tentar de novo</button></>
                  : <><LoaderCircle aria-hidden="true" className="size-9 text-brand motion-safe:animate-spin" /><p className="text-xl font-extrabold">Abrindo o seu pedido…</p></>}
              </div>
            </Part>
          ) : order.status === 'Refunded' ? <Part><Refunded number={order.number} /></Part> : <>
            {shut && <Part><Door order={order} heading={heading} /></Part>}
            {opened && <Part><Done order={order} heading={heading} /></Part>}
            {renewed && <Part><Renewed order={order} heading={heading} /></Part>}
            {held && !pays && <Part><div><Title heading={heading}>Pagamento confirmado</Title><p role="status" className="mt-1.5 text-base leading-relaxed text-muted">{heldRenewal}</p></div></Part>}
            {pays && (
              <Part ref={payment}>
                {unreachable && <PaymentsUnreachable onRetry={askPayments} />}
                {held && <p role="status" className="text-base leading-relaxed text-muted">{heldRenewal}</p>}
                <PaymentPending order={order} payments={payments} said={said} heading={first((!order.opened || order.renewal) && !shut && !renewed)} onSay={setSaid} onOrder={answer('payment')}
                  onCheck={() => load(true)} onAccess={creates ? toAccess : undefined} />
              </Part>
            )}
            {creates && <Part><CreateAccess order={order} onCreated={answer('password')} heading={first(!pays)} /></Part>}
          </>}
        </main>
        {order && <OrderReceipt order={order} />}
      </div>
    </div>
  );
}

/** A part of the page, with one matter of its own. Brought into view, it takes back the room the site leaves for a header that stays, which this page has not. */
function Part({ ref, children }: { ref?: Ref<HTMLElement>; children: ReactNode }) {
  return <section ref={ref} className="flex min-w-0 -scroll-mt-20 flex-col gap-7 rounded-[28px] bg-surface p-6 sm:p-9">{children}</section>;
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
