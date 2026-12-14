import { ArrowRight, LoaderCircle, MessageCircle } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { button, stepTitle } from '../components/ui';
import { converted } from '../lib/ads';
import { whatsapp } from '../lib/contact';
import { CardPending } from './CardPending';
import { Charging } from './Charging';
import { CheckoutHeader } from './CheckoutHeader';
import { Confirming } from './Confirming';
import { CreateAccess } from './CreateAccess';
import { Done } from './Done';
import { OrderReceipt } from './OrderReceipt';
import { OrderError, paymentsState, readOrder, renewPix, type Order, type PaymentsState } from './payment';
import { forgetTicket, openCardPage, takeTicketFromAddress, ticket } from './ticket';

/** How often the page asks whether the payment entered. */
const every = 5_000;

/** An order, from the payment to the portal. It opens by the ticket this device holds, after the checkout or from the e-mail. */
export default function OrderPage() {
  const [order, setOrder] = useState<Order | null>(null);
  const [missing, setMissing] = useState(() => ticket() === null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [payments, setPayments] = useState<PaymentsState | null>(null);
  const heading = useRef<HTMLHeadingElement>(null);
  const seen = useRef<Order['status'] | null>(null);
  const status = order?.status;
  /** A card was sent from its own page and the bank's answer has not come back. */
  const confirming = order?.confirming ?? false;

  const show = useCallback((next: Order) => {
    seen.current = next.status;
    if (next.status === 'Active') forgetTicket();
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
      setError(asked && next.status === 'Pending' ? 'O pagamento ainda não apareceu. O Pix costuma levar alguns segundos; esta página avisa sozinha.' : null);
    } catch (refusal) {
      if (refusal instanceof OrderError && refusal.code === 'order.not_found') { forgetTicket(); setMissing(true); }
      // a round that fails while waiting is followed by another one: only what the person asked for says so
      else if (asked || !seen.current) setError(refusal instanceof Error ? refusal.message : null);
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

  useEffect(() => {
    if (status !== 'Pending') return;
    // a Pix tells the server when it is paid; a card whose answer did not come is asked of the gateway itself
    const again = () => { if (!document.hidden) void load(confirming, false); };
    const timer = window.setInterval(again, every);
    document.addEventListener('visibilitychange', again);
    return () => { window.clearInterval(timer); document.removeEventListener('visibilitychange', again); };
  }, [status, confirming, load]);

  useEffect(() => { if (status) heading.current?.focus({ preventScroll: true }); }, [status, confirming]);

  /** The sale, once the money entered; the gateway's test environment sells nothing. */
  const sold = (status === 'Paid' || status === 'Active') && payments?.on === true && !payments.test;
  useEffect(() => {
    if (sold && order) converted('purchase', { id: order.number, value: order.value });
    // once for the order, and not again when it goes from paid to active
  }, [sold, order?.number]);

  const act = async (work: () => Promise<void>) => {
    setBusy(true);
    setError(null);
    try { await work(); } catch (refusal) { setError(refusal instanceof Error ? refusal.message : null); } finally { setBusy(false); }
  };

  const opening = <><LoaderCircle aria-hidden="true" className="size-9 text-brand motion-safe:animate-spin" /><p className="text-xl font-extrabold">Abrindo o seu pedido…</p></>;

  return (
    <div className="min-h-dvh bg-canvas">
      <CheckoutHeader test={payments?.test ?? false} />
      <div className="mx-auto grid max-w-[1180px] items-start gap-6 px-5 pt-8 pb-16 sm:px-8 sm:pt-10 lg:grid-cols-[minmax(0,1fr)_360px]">
        <main className="flex min-w-0 flex-col gap-7 rounded-[28px] bg-surface p-6 sm:p-9">
          {missing ? <Missing /> : !order ? (
            <div className="flex min-h-[260px] flex-col items-center justify-center gap-4 text-center" role="status">
              {error ? <><p className="text-base text-muted">{error}</p><button type="button" onClick={() => { setError(null); void load(false); }} className={button('outline', 'sm')}>Tentar de novo</button></>
                : opening}
            </div>
          ) : order.status === 'Pending' ? (
            order.confirming ? <Confirming heading={heading} />
              // the buyer chose the card and has not typed one that paid: whether a card is still taken is asked first
              : order.method === 'Card' && !order.pixCode ? (
                payments
                  ? <CardPending card={payments.card} busy={busy} error={error} heading={heading} onCard={() => openCardPage(order.ticket)}
                    onPix={() => void act(async () => show(await renewPix(order.ticket)))} />
                  : <div className="flex min-h-[260px] flex-col items-center justify-center gap-4 text-center" role="status">{opening}</div>
              ) : (
                <Charging key={order.pixCode} order={order} busy={busy} error={error} heading={heading} onCheck={() => void act(() => load(true))}
                  onCard={payments?.card ? () => openCardPage(order.ticket) : undefined}
                  onRenew={() => void act(async () => {
                    const next = await renewPix(order.ticket);
                    show(next);
                    if (next.status === 'Pending' && !next.confirming && next.pixCode === order.pixCode) setError('Este código ainda vale: pode pagar com ele.');
                  })} />
              )
          ) : order.status === 'Paid' ? <CreateAccess order={order} onCreated={show} heading={heading} />
            : order.status === 'Active' ? <Done order={order} heading={heading} />
              : <Refunded number={order.number} />}
        </main>
        {order && <OrderReceipt order={order} />}
      </div>
    </div>
  );
}

function Missing() {
  return (
    <div className="flex flex-col items-start gap-5">
      <div>
        <h1 className={stepTitle}>Nenhum pedido aberto aqui</h1>
        <p className="mt-1.5 text-base leading-relaxed text-muted">Se você já pagou, abra o link que mandamos por e-mail. Se o portal já foi criado, entre pelo endereço da empresa.</p>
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
