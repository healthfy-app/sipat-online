import { useRef, type FormEvent } from 'react';
import { useLocation } from 'react-router-dom';
import { cnpjKey } from '../lib/forms';
import { atResale } from '../plans';
import { AdminStep } from './AdminStep';
import { CheckoutHeader } from './CheckoutHeader';
import { checkAdmin, checkCompany, fieldOrder, missing } from './checks';
import { CompanyStep } from './CompanyStep';
import { OrderSummary } from './OrderSummary';
import { PaymentChoice } from './PaymentChoice';
import { usePartnerPurchase } from './PartnerPurchase';
import { RenewalOpening } from './RenewalOpening';
import { StepList } from './StepList';
import { usePlaceOrder } from './submitPurchase';
import { keepTicket, linkTicket, orderPage } from './ticket';
import { useCheckoutDetails } from './useCheckoutDetails';
import { useCheckoutSteps, type Step } from './useCheckoutSteps';
import { usePlanChoice } from './usePlanChoice';
import { useStepArrival } from './useStepArrival';
import { useWayChoice } from './useWayChoice';

/**
 * The purchase, in three steps beside the order. It starts from the plan and people the home page chose, and ends when the
 * server takes the order: the payment and the portal are on the order's own page (OrderPage).
 */
export default function CheckoutPage() {
  const location = useLocation();
  const { plan, setPlan, people, setPeople, count, price } = usePlanChoice();
  const { step, forward, go: moveTo, finish } = useCheckoutSteps();

  // another SIPAT of a company that exists: the link of the company's panel carries a ticket, and the server tells what it points to
  const renewalTicket = linkTicket(location.search, location.hash, 'renovar');
  // a new company of a partner: the link of the partner's panel carries a ticket, and the prices are the partner's
  const seller = usePartnerPurchase(renewalTicket ? null : linkTicket(location.search, location.hash, 'parceiro'));
  const details = useCheckoutDetails(renewalTicket);
  const { setErrors, cnpj, company, address, name, email, phone, lookup, renewal, fixed } = details;

  const { payments, unreachable, retry: askPayments, ways, way, setChosen } = useWayChoice();
  const heading = useRef<HTMLHeadingElement>(null);
  const panel = useRef<HTMLElement>(null);
  const placed = usePlaceOrder({
    onPlaced: order => { keepTicket(order.ticket); finish(orderPage); },
    onAddressRefused: message => { go(1); setErrors({ key: message }); },
  });

  const go = (next: Step) => { setErrors({}); placed.clearRefusal(); moveTo(next); };

  useStepArrival(step, heading, panel, reached => {
    const short = missing(reached, { cnpj, company, address }, fixed !== null, details);
    if (!short) return;
    go(short.step);
    setErrors(short.errors);
  });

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

  const pay = () => {
    if (price.kind !== 'value' || seller.waiting) return;
    void placed.place({ plan, people: count, value: price.value, cnpj: cnpjKey(cnpj), company: company.trim(), key: address, name: name.trim(), email: email.trim(), phone, ...(fixed && renewalTicket ? { renewalTicket } : {}), ...(seller.ticket ? { partnerTicket: seller.ticket } : {}) }, way);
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
              busy={placed.placing || (payments === null && !unreachable)} held={seller.waiting} onRetry={unreachable ? askPayments : undefined} error={placed.refusal} plan={plan} people={count} ways={ways} way={way} onWay={setChosen}
              onBack={() => go(2)} onPay={pay} heading={heading} className={motion} />
          )}
        </main>

        <OrderSummary plan={plan} onPlan={setPlan} people={people} onPeople={setPeople} locked={placed.placing} resale={atResale() || seller.waiting} ways={ways} slow={way === 'boleto'}
          client={{ company: lookup.state === 'found' ? lookup.legal : company.trim(), cnpj, name: name.trim(), email: email.trim() }} />
      </div>
    </div>
  );
}
