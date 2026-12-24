import { useEffect, useRef, useState, type FormEvent } from 'react';
import { useLocation, useSearchParams } from 'react-router-dom';
import { cnpjKey } from '../lib/forms';
import { atResale, isPlanName, openingPlan, peopleFrom, priceOf, type PlanName } from '../plans';
import { AdminStep } from './AdminStep';
import { CheckoutHeader } from './CheckoutHeader';
import { checkAdmin, checkCompany, fieldOrder, missing } from './checks';
import { CompanyStep } from './CompanyStep';
import { OrderSummary } from './OrderSummary';
import { PaymentChoice } from './PaymentChoice';
import { OrderError, type NewOrder } from './payment';
import { usePartnerPurchase } from './PartnerPurchase';
import { RenewalOpening } from './RenewalOpening';
import { StepList } from './StepList';
import { useSubmitPurchase } from './submitPurchase';
import { keepTicket, linkTicket, orderPage } from './ticket';
import { useCheckoutDetails } from './useCheckoutDetails';
import { useCheckoutSteps, type Step } from './useCheckoutSteps';
import { usePayments } from './usePayments';
import { waysOf, type Way } from './ways';

/**
 * The purchase, in three steps beside the order. It starts from the plan and people the home page chose, and ends when the
 * server takes the order: the payment and the portal are on the order's own page (OrderPage).
 */
export default function CheckoutPage() {
  const [params] = useSearchParams();
  const location = useLocation();
  const fromHome = params.get('plano');
  const [plan, setPlan] = useState<PlanName>(isPlanName(fromHome) ? fromHome : openingPlan);
  const [people, setPeople] = useState(params.get('pessoas') ?? '120');
  const { step, forward, go: moveTo, finish } = useCheckoutSteps();

  // another SIPAT of a company that exists: the link of the company's panel carries a ticket, and the server tells what it points to
  const renewalTicket = linkTicket(location.search, location.hash, 'renovar');
  // a new company of a partner: the link of the partner's panel carries a ticket, and the prices are the partner's
  const seller = usePartnerPurchase(renewalTicket ? null : linkTicket(location.search, location.hash, 'parceiro'));
  const details = useCheckoutDetails(renewalTicket);
  const { setErrors, cnpj, company, address, name, email, phone, lookup, renewal, fixed } = details;

  const { payments, unreachable, retry: askPayments } = usePayments();
  const [chosen, setChosen] = useState<Way>('pix');
  const [placing, setPlacing] = useState(false);
  const [refusal, setRefusal] = useState<string | null>(null);
  const heading = useRef<HTMLHeadingElement>(null);
  const panel = useRef<HTMLElement>(null);
  const firstStep = useRef(true);
  const sendBack = useRef((_: Step) => {});
  const submit = useSubmitPurchase();

  const count = peopleFrom(people);
  const price = priceOf(plan, count);
  const ways = waysOf(payments);
  const way = ways.includes(chosen) ? chosen : ways[0] ?? 'pix';

  // the page arrives once: its title
  useEffect(() => {
    document.title = 'Contratar · SIPAT Online';
  }, []);

  // Each new step is announced by its heading, and brought into view on a phone where the form starts above the screen.
  useEffect(() => {
    if (firstStep.current) { firstStep.current = false; return; }
    heading.current?.focus({ preventScroll: true });
    if (panel.current && panel.current.getBoundingClientRect().top < 0) panel.current.scrollIntoView({ block: 'start' });
  }, [step]);

  const go = (next: Step) => { setErrors({}); setRefusal(null); moveTo(next); };

  // the page of the order is fetched before it is needed: paying leads straight to it
  useEffect(() => {
    if (step === 3) void import('./OrderPage').catch(() => undefined);
  }, [step]);

  // the browser's "forward" reaches a step without the checks of the ones before; asked once at each arrival, with what
  // was typed up to then
  sendBack.current = reached => {
    const short = missing(reached, { cnpj, company, address }, fixed !== null, details);
    if (!short) return;
    go(short.step);
    setErrors(short.errors);
  };
  useEffect(() => { sendBack.current(step); }, [step]);

  const next = (event: FormEvent) => {
    event.preventDefault();
    const found = step === 1 ? checkCompany({ cnpj, company, address }, fixed !== null) : checkAdmin(details);
    if (Object.keys(found).length) {
      setErrors(found);
      const first = fieldOrder.find(item => found[item]);
      if (first) document.getElementById(`campo-${first}`)?.focus();
      return;
    }
    go(step === 1 ? 2 : 3);
  };

  const pay = async () => {
    if (price.kind !== 'value' || seller.waiting) return;
    setPlacing(true);
    setRefusal(null);
    try {
      const purchase: Omit<NewOrder, 'request'> = { plan, people: count, value: price.value, cnpj: cnpjKey(cnpj), company: company.trim(), key: address, name: name.trim(), email: email.trim(), phone, ...(fixed && renewalTicket ? { renewalTicket } : {}), ...(seller.ticket ? { partnerTicket: seller.ticket } : {}) };
      const order = await submit(purchase, way);
      keepTicket(order.ticket);
      finish(orderPage);
    } catch (problem) {
      setPlacing(false);
      const message = problem instanceof Error ? problem.message : 'Não foi possível gerar a cobrança. Tente de novo.';
      if (problem instanceof OrderError && (problem.code === 'order.key.taken' || problem.code.startsWith('tenant.key'))) {
        go(1);
        setErrors({ key: message });
      } else setRefusal(message);
    }
  };

  const open = renewal === null || renewal.state === 'ready';
  const motion = forward ? 'motion-safe:animate-step-next' : 'motion-safe:animate-step-back';

  return (
    <div className="min-h-dvh bg-canvas">
      <CheckoutHeader test={payments?.test ?? false} />
      <div className="mx-auto grid max-w-[1180px] items-start gap-6 px-5 pt-8 pb-16 sm:px-8 sm:pt-10 lg:grid-cols-[minmax(0,1fr)_360px]">
        <main ref={panel} className="flex min-w-0 scroll-mt-4 flex-col gap-7 rounded-[28px] bg-surface p-6 sm:p-9">
          <RenewalOpening renewal={renewal} onRetry={details.retry} heading={heading} />
          {seller.notice}
          {open && <StepList step={step} />}
          {open && step === 1 && (
            <CompanyStep key="empresa" details={details} partner={seller.ticket !== null} onSubmit={next} heading={heading} className={motion} />
          )}
          {open && step === 2 && (
            <AdminStep key="administrador" details={details} onSubmit={next} onBack={() => go(1)} heading={heading} className={motion} />
          )}
          {open && step === 3 && (
            <PaymentChoice key="pagamento" renewal={fixed !== null} proposal={price.kind === 'proposal'} off={payments !== null && !payments.on}
              busy={placing || (payments === null && !unreachable)} held={seller.waiting} onRetry={unreachable ? askPayments : undefined} error={refusal} plan={plan} people={count} ways={ways} way={way} onWay={setChosen}
              onBack={() => go(2)} onPay={() => void pay()} heading={heading} className={motion} />
          )}
        </main>

        <OrderSummary plan={plan} onPlan={setPlan} people={people} onPeople={setPeople} locked={placing} resale={atResale() || seller.waiting} ways={ways} slow={way === 'boleto'}
          client={{ company: lookup.state === 'found' ? lookup.legal : company.trim(), cnpj, name: name.trim(), email: email.trim() }} />
      </div>
    </div>
  );
}
