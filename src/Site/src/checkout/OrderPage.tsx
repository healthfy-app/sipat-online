import { ArrowRight, Check, LoaderCircle, MessageCircle } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { button, stepTitle } from '../components/ui';
import { whatsapp } from '../lib/contact';
import { mark } from '../lib/funnel';
import { bracketText } from '../plans';
import { Charging } from './Charging';
import { CheckoutHeader } from './CheckoutHeader';
import { CreateAccess } from './CreateAccess';
import { Done } from './Done';
import { changeMethod, methodNames, OrderError, paymentsState, readOrder, type Method, type Order } from './payment';
import { forgetTicket, takeTicketFromAddress, ticket } from './ticket';

/** How often the page asks whether the payment entered. */
const every = 5_000;

const money = (value: number) => value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });

/** An order, from the payment to the portal. It opens by the ticket this device holds, after the checkout or from the e-mail. */
export default function OrderPage() {
  const [order, setOrder] = useState<Order | null>(null);
  const [missing, setMissing] = useState(() => ticket() === null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [test, setTest] = useState(false);
  const heading = useRef<HTMLHeadingElement>(null);
  const seen = useRef<Order['status'] | null>(null);
  const status = order?.status;

  const show = useCallback((next: Order) => {
    // counted when the payment is seen entering here; a page opened later from the e-mail does not count it again
    if (seen.current === 'Pending' && next.status === 'Paid') {
      mark('concluiu_a_compra', { plano: next.plan, pessoas: next.people, forma: methodNames[next.method.toLowerCase() as Method] });
    }
    seen.current = next.status;
    if (next.status === 'Active') forgetTicket();
    setOrder(next);
  }, []);

  const load = useCallback(async (check: boolean) => {
    const mine = ticket();
    if (!mine) return;
    try {
      const next = await readOrder(mine, check);
      show(next);
      setMissing(false);
      setError(check && next.status === 'Pending' ? 'O pagamento ainda não apareceu. Pix e cartão costumam levar alguns segundos; esta página avisa sozinha.' : null);
    } catch (refusal) {
      if (refusal instanceof OrderError && refusal.code === 'order.not_found') { forgetTicket(); setMissing(true); }
      // a round that fails while waiting is followed by another one: only what the person asked for says so
      else if (check || !seen.current) setError(refusal instanceof Error ? refusal.message : null);
    }
  }, [show]);

  useEffect(() => {
    document.title = 'Seu pedido · SIPAT Online';
    void paymentsState().then(state => setTest(state.test));
    void load(false);
    // the link of the e-mail, opened over this same page
    const arrived = () => { takeTicketFromAddress(); void load(false); };
    window.addEventListener('hashchange', arrived);
    return () => window.removeEventListener('hashchange', arrived);
  }, [load]);

  useEffect(() => {
    if (status !== 'Pending') return;
    const timer = window.setInterval(() => { if (!document.hidden) void load(false); }, every);
    const back = () => { if (!document.hidden) void load(false); };
    document.addEventListener('visibilitychange', back);
    return () => { window.clearInterval(timer); document.removeEventListener('visibilitychange', back); };
  }, [status, load]);

  useEffect(() => { if (status) heading.current?.focus({ preventScroll: true }); }, [status]);

  const act = async (work: () => Promise<void>) => {
    setBusy(true);
    setError(null);
    try { await work(); } catch (refusal) { setError(refusal instanceof Error ? refusal.message : null); } finally { setBusy(false); }
  };

  return (
    <div className="min-h-dvh bg-canvas">
      <CheckoutHeader test={test} />
      <div className="mx-auto grid max-w-[1180px] items-start gap-6 px-5 pt-8 pb-16 sm:px-8 sm:pt-10 lg:grid-cols-[minmax(0,1fr)_360px]">
        <main className="flex min-w-0 flex-col gap-7 rounded-[28px] bg-surface p-6 sm:p-9">
          {missing ? <Missing /> : !order ? (
            <div className="flex min-h-[260px] flex-col items-center justify-center gap-4 text-center" role="status">
              {error ? <><p className="text-base text-muted">{error}</p><button type="button" onClick={() => { setError(null); void load(false); }} className={button('outline', 'sm')}>Tentar de novo</button></>
                : <><LoaderCircle aria-hidden="true" className="size-9 text-brand motion-safe:animate-spin" /><p className="text-xl font-extrabold">Abrindo o seu pedido…</p></>}
            </div>
          ) : order.status === 'Pending' ? (
            <Charging key={order.method} order={order} busy={busy} error={error} heading={heading} onCheck={() => void act(() => load(true))}
              onMethod={method => void act(async () => {
                show(await changeMethod(order.ticket, method));
                mark('gerou_o_pagamento', { plano: order.plan, pessoas: order.people, forma: methodNames[method] });
              })} />
          ) : order.status === 'Paid' ? <CreateAccess order={order} onCreated={show} heading={heading} />
            : order.status === 'Active' ? <Done order={order} heading={heading} />
              : <Refunded number={order.number} />}
        </main>
        {order && (
          <aside aria-labelledby="pedido-titulo" className="flex flex-col gap-5 rounded-[28px] bg-surface p-6 sm:p-7 lg:sticky lg:top-6">
            <div className="flex items-center justify-between gap-3">
              <h2 id="pedido-titulo" className="text-xl font-extrabold">Seu pedido</h2>
              {(status === 'Paid' || status === 'Active') && <span className="inline-flex items-center gap-1.5 rounded-full bg-mint-100 px-3 py-1.5 text-[13px] font-extrabold text-leaf motion-safe:animate-pop"><Check aria-hidden="true" className="size-4" />Pago</span>}
            </div>
            <dl className="flex flex-col gap-2.5 text-[15px]">
              <Line label="Número" value={order.number} />
              <Line label="Empresa" value={order.company} hidden />
              <Line label="Plano" value={order.plan} />
              <Line label="Pessoas" value={bracketText(order.people)} />
              <Line label="Validade" value="uma SIPAT, 30 dias de acesso" />
              <div className="mt-1 flex items-baseline justify-between gap-3 border-t border-hairline pt-3.5">
                <dt className="text-[17px] font-extrabold">Total</dt>
                <dd className="font-display text-3xl font-extrabold tracking-[-0.02em]">{money(order.value)}</dd>
              </div>
            </dl>
          </aside>
        )}
      </div>
    </div>
  );
}

function Line({ label, value, hidden }: { label: string; value: string; hidden?: boolean }) {
  return <div className="flex justify-between gap-3"><dt className="text-muted">{label}</dt><dd className={hidden ? 'ph-no-capture text-right font-bold break-words' : 'text-right font-bold'}>{value}</dd></div>;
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
