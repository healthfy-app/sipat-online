import { ArrowLeft, ArrowRight, Check, Info, LoaderCircle } from 'lucide-react';
import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { button, errorText, field, stepTitle } from '../components/ui';
import { isKey, keyFrom, portalDomain, reservedKeys } from '../lib/address';
import { privacyPage } from '../lib/company';
import { cn } from '../lib/cn';
import { cnpjKey, displayName, isCnpj, isEmail, isPhone, maskCnpj, maskPhone } from '../lib/forms';
import { isPlanName, peopleFrom, priceOf, type PlanName } from '../plans';
import { CheckoutHeader } from './CheckoutHeader';
import { CompanyRecord, useCompanyRecord } from './CompanyRecord';
import { Field } from './Field';
import { OrderSummary } from './OrderSummary';
import { PaymentChoice } from './PaymentChoice';
import { OrderError, isKnownCompany, paymentsState, newRequest, placeOrder, readRenewal, type NewOrder, type PaymentsState, type Renewal } from './payment';
import { keepTicket, orderPage } from './ticket';
import { waysOf, type Way } from './ways';

type Step = 1 | 2 | 3;
type Errors = Partial<Record<'cnpj' | 'company' | 'key' | 'name' | 'email' | 'phone' | 'terms', string>>;

const stepNames = ['Empresa', 'Administrador', 'Pagamento'];
const expiredLink = 'Este link de renovação venceu. Peça outro no painel da empresa.';
const unavailableLink = 'Não foi possível abrir a renovação agora. Tente de novo.';
const knownNotice = "Essa empresa já é cliente da SIPAT Online. Para fazer outra SIPAT no mesmo endereço, use 'Fazer outra SIPAT' no painel da empresa.";

/**
 * The purchase, in three steps beside the order. It starts from the plan and people the home page chose, and ends when the
 * server takes the order: the payment and the portal are on the order's own page (OrderPage).
 */
export default function CheckoutPage() {
  const [params] = useSearchParams();
  const navigate = useNavigate();
  const fromHome = params.get('plano');
  const [plan, setPlan] = useState<PlanName>(isPlanName(fromHome) ? fromHome : 'Ouro');
  const [people, setPeople] = useState(params.get('pessoas') ?? '120');
  const [step, setStep] = useState<Step>(1);
  const [forward, setForward] = useState(true);
  const [errors, setErrors] = useState<Errors>({});

  const [cnpj, setCnpj] = useState('');
  const [company, setCompany] = useState('');
  const companyTyped = useRef(false);
  const [key, setKey] = useState('');
  const [keyTyped, setKeyTyped] = useState(false);
  // the Receita's record gives the company a name to start from, unless the visitor already typed one
  const lookup = useCompanyRecord(cnpj, (legal, trade) => { if (!companyTyped.current) setCompany(displayName(legal, trade)); });

  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [terms, setTerms] = useState(false);

  // another SIPAT of a company that exists: the link of the company's panel carries a ticket, and the server tells what it points to
  const renewalTicket = params.get('renovar');
  const [renewal, setRenewal] = useState<{ state: 'loading' } | { state: 'ready'; data: Renewal } | { state: 'refused'; message: string; retry: boolean } | null>(renewalTicket ? { state: 'loading' } : null);
  const [attempt, setAttempt] = useState(0);
  const fixed = renewal?.state === 'ready' ? renewal.data : null;

  // a returning customer is warned once for each CNPJ that adds up, never for a key pressed, and the purchase goes on either way
  const [knownCnpj, setKnownCnpj] = useState<string | null>(null);
  const askedCnpj = useRef('');

  const [payments, setPayments] = useState<PaymentsState | null>(null);
  const [chosen, setChosen] = useState<Way>('pix');
  const [placing, setPlacing] = useState(false);
  const [refusal, setRefusal] = useState<string | null>(null);
  const heading = useRef<HTMLHeadingElement>(null);
  const panel = useRef<HTMLElement>(null);
  const firstStep = useRef(true);
  /** The last purchase sent and its request's id: trying the same one again must not make a second order. */
  const sent = useRef({ content: '', request: '' });

  const address = fixed ? fixed.key : keyTyped ? key : keyFrom(company);
  const count = peopleFrom(people);
  const price = priceOf(plan, count);
  const ways = waysOf(payments);
  const way = ways.includes(chosen) ? chosen : ways[0] ?? 'pix';

  // the page arrives once: its title
  useEffect(() => {
    document.title = 'Contratar · SIPAT Online';
    void paymentsState().then(setPayments);
  }, []);

  useEffect(() => {
    if (!renewalTicket) return;
    let current = true;
    readRenewal(renewalTicket).then(data => {
      if (!current) return;
      // the name and the address are the company's; the buyer's own data start from who bought last, and may be changed
      companyTyped.current = true;
      setCompany(data.company);
      setCnpj(data.cnpj ? maskCnpj(data.cnpj) : '');
      setName(data.name ?? '');
      setEmail(data.email ?? '');
      setRenewal({ state: 'ready', data });
    }, problem => {
      if (!current) return;
      // only a ticket the server calls invalid or ended is "venceu"; a failure on the way (offline, 5xx) can be tried again
      const ended = problem instanceof OrderError && problem.code.startsWith('order.renewal');
      setRenewal({ state: 'refused', message: ended ? expiredLink : unavailableLink, retry: !ended });
    });
    return () => { current = false; };
  }, [renewalTicket, attempt]);

  useEffect(() => {
    if (renewalTicket || !isCnpj(cnpj)) return;
    const asked = cnpjKey(cnpj);
    if (askedCnpj.current === asked) return;
    askedCnpj.current = asked;
    void isKnownCompany(asked).then(known => { if (known && askedCnpj.current === asked) setKnownCnpj(asked); });
  }, [cnpj, renewalTicket]);

  // Each new step is announced by its heading, and brought into view on a phone where the form starts above the screen.
  useEffect(() => {
    if (firstStep.current) { firstStep.current = false; return; }
    heading.current?.focus({ preventScroll: true });
    if (panel.current && panel.current.getBoundingClientRect().top < 0) panel.current.scrollIntoView({ block: 'start' });
  }, [step]);

  const go = (next: Step, ahead: boolean) => { setForward(ahead); setErrors({}); setRefusal(null); setStep(next); };

  const check = (): Errors => {
    const found: Errors = {};
    if (step === 1) {
      if (!isCnpj(cnpj)) found.cnpj = 'Confira o CNPJ: são 14 caracteres, e os dois últimos são os dígitos que conferem o número.';
      if (!fixed && !company.trim()) found.company = 'Digite o nome da empresa.';
      if (!fixed && !isKey(address)) found.key = reservedKeys.includes(address) ? 'Esse endereço é da própria plataforma. Escolha outro.' : 'Use letras, números e hífen, sem hífen no começo ou no fim.';
    }
    if (step === 2) {
      if (name.trim().length < 2) found.name = 'Digite o nome de quem vai administrar.';
      if (!isEmail(email)) found.email = 'Confira o e-mail: é com ele que você vai entrar.';
      if (!isPhone(phone)) found.phone = 'Digite o celular com DDD.';
      if (!terms) found.terms = 'Para continuar, aceite a política de privacidade.';
    }
    return found;
  };

  const next = (event: FormEvent) => {
    event.preventDefault();
    const found = check();
    if (Object.keys(found).length) {
      setErrors(found);
      const first = (['cnpj', 'company', 'key', 'name', 'email', 'phone', 'terms'] as const).find(item => found[item]);
      if (first) document.getElementById(`campo-${first}`)?.focus();
      return;
    }
    go(step === 1 ? 2 : 3, true);
  };

  const pay = async () => {
    if (price.kind !== 'value') return;
    setPlacing(true);
    setRefusal(null);
    try {
      const purchase: Omit<NewOrder, 'request'> = { plan, people: count, value: price.value, cnpj: cnpjKey(cnpj), company: company.trim(), key: address, name: name.trim(), email: email.trim(), phone, ...(fixed && renewalTicket ? { renewalTicket } : {}) };
      const content = JSON.stringify(purchase);
      if (sent.current.content !== content) sent.current = { content, request: newRequest() };
      const order = await placeOrder({ ...purchase, request: sent.current.request }, way);
      keepTicket(order.ticket);
      navigate(orderPage);
    } catch (problem) {
      setPlacing(false);
      const message = problem instanceof Error ? problem.message : 'Não foi possível gerar a cobrança. Tente de novo.';
      if (problem instanceof OrderError && (problem.code === 'order.key.taken' || problem.code.startsWith('tenant.key'))) {
        go(1, false);
        setErrors({ key: message });
      } else setRefusal(message);
    }
  };

  const clear = (field: keyof Errors) => setErrors(current => (current[field] ? { ...current, [field]: undefined } : current));
  const described = (field: keyof Errors, hint?: boolean) => (errors[field] ? `campo-${field}-erro` : hint ? `campo-${field}-dica` : undefined);
  const open = renewal === null || renewal.state === 'ready';
  const motion = forward ? 'motion-safe:animate-step-next' : 'motion-safe:animate-step-back';

  return (
    <div className="min-h-dvh bg-canvas">
      <CheckoutHeader test={payments?.test ?? false} />
      <div className="mx-auto grid max-w-[1180px] items-start gap-6 px-5 pt-8 pb-16 sm:px-8 sm:pt-10 lg:grid-cols-[minmax(0,1fr)_360px]">
        <main ref={panel} className="flex min-w-0 scroll-mt-4 flex-col gap-7 rounded-[28px] bg-surface p-6 sm:p-9">
          {renewal?.state === 'loading' && (
            <div role="status" className="flex min-h-[260px] flex-col items-center justify-center gap-4 text-center">
              <LoaderCircle aria-hidden="true" className="size-9 text-brand motion-safe:animate-spin" />
              <p className="text-xl font-extrabold">Abrindo a renovação…</p>
            </div>
          )}

          {renewal?.state === 'refused' && (
            <div className="flex flex-col items-start gap-5">
              <div>
                <h1 ref={heading} tabIndex={-1} className={stepTitle}>Não foi possível abrir a renovação</h1>
                <p role="alert" className="mt-1.5 text-base leading-relaxed text-muted">{renewal.message}</p>
              </div>
              <div className="flex flex-wrap gap-3">
                {renewal.retry && <button type="button" onClick={() => { setRenewal({ state: 'loading' }); setAttempt(attempt + 1); }} className={button('signal')}>Tentar de novo</button>}
                <Link to="/contratar" className={button('outline')}>Contratar uma nova SIPAT <ArrowRight aria-hidden="true" className="size-[18px]" /></Link>
              </div>
            </div>
          )}

          {open && <ol aria-label="Etapas da compra" className="flex flex-wrap gap-2 sm:gap-2.5">
            {stepNames.map((label, index) => {
              const number = index + 1;
              const now = number === step;
              const done = number < step;
              return (
                <li key={label} aria-current={now ? 'step' : undefined}
                  className={cn('flex items-center gap-2.5 rounded-full py-2 pr-3.5 pl-2 text-sm font-bold transition-colors duration-300', now ? 'bg-forest-900 text-white dark:bg-mint-300 dark:text-forest-950' : done ? 'bg-mint-50 text-leaf' : 'bg-canvas text-muted')}>
                  <span className={cn('grid size-7 place-items-center rounded-full text-[13px] font-extrabold transition-colors duration-300', now ? 'bg-signal text-forest-900' : done ? 'bg-brand text-white dark:text-forest-950' : 'bg-surface text-muted')}>
                    {done ? <Check aria-hidden="true" className="size-4" /> : number}
                  </span>
                  {label}{done && <span className="sr-only"> (feita)</span>}
                </li>
              );
            })}
          </ol>}

          {open && step === 1 && (
            <form key="empresa" onSubmit={next} noValidate className={cn('flex flex-col gap-5', motion)}>
              <div>
                <h1 ref={heading} tabIndex={-1} className={stepTitle}>{fixed ? 'Outra SIPAT da sua empresa' : 'Sua empresa'}</h1>
                <p className="mt-1.5 text-base text-muted">{fixed ? 'A empresa e o endereço do portal continuam os mesmos. Confira o CNPJ de quem compra.' : 'Com o CNPJ a gente preenche o resto.'}</p>
              </div>
              <Field id="campo-cnpj" label="CNPJ" error={errors.cnpj}>
                <input id="campo-cnpj" value={cnpj} onChange={event => { setCnpj(maskCnpj(event.target.value)); clear('cnpj'); }} placeholder="00.000.000/0000-00"
                  autoComplete="off" autoCapitalize="characters" spellCheck={false} aria-invalid={!!errors.cnpj} aria-describedby={described('cnpj')} className={field} />
                <CompanyRecord lookup={lookup} />
                {knownCnpj !== null && isCnpj(cnpj) && cnpjKey(cnpj) === knownCnpj && (
                  <p role="status" className="mt-2 flex items-start gap-2 text-sm leading-relaxed font-semibold text-muted">
                    <Info aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-brand" />{knownNotice}
                  </p>
                )}
              </Field>
              {fixed ? (
                <dl className="flex flex-col gap-1 rounded-[20px] bg-canvas px-5 py-4 text-[15px]">
                  <div className="flex flex-wrap gap-x-2"><dt className="text-muted">Empresa:</dt><dd className="font-bold [overflow-wrap:anywhere]">{fixed.company}</dd></div>
                  <div className="flex flex-wrap gap-x-2"><dt className="text-muted">Endereço:</dt><dd className="font-bold [overflow-wrap:anywhere]">{fixed.key}.{portalDomain()}</dd></div>
                </dl>
              ) : <>
              <Field id="campo-company" label="Nome da empresa, como as pessoas vão ver" error={errors.company}>
                <input id="campo-company" value={company} onChange={event => { setCompany(event.target.value); companyTyped.current = true; clear('company'); }}
                  autoComplete="organization" aria-invalid={!!errors.company} aria-describedby={described('company')} className={field} />
              </Field>
              <Field id="campo-key" label="Endereço do portal da empresa" error={errors.key} hint="É o link que as pessoas da empresa vão usar para entrar.">
                <div className={cn('flex h-13 items-center overflow-hidden rounded-[14px] border-[1.5px] bg-surface transition-[border-color,box-shadow] duration-150 focus-within:ring-4',
                  errors.key ? 'border-danger focus-within:ring-danger/15' : 'border-line-strong focus-within:border-brand focus-within:ring-brand/15')}>
                  <input id="campo-key" value={address} onChange={event => { setKey(event.target.value.toLowerCase().replace(/\s/g, '-')); setKeyTyped(true); clear('key'); }}
                    autoComplete="off" autoCapitalize="none" spellCheck={false} placeholder="suaempresa" aria-invalid={!!errors.key} aria-describedby={described('key', true)}
                    className="h-full min-w-0 flex-1 bg-transparent pr-1 pl-3.5 text-right text-base font-bold text-brand outline-none placeholder:font-semibold placeholder:text-muted/60" />
                  <span className="pr-3.5 pl-0.5 font-semibold text-muted">.{portalDomain()}</span>
                </div>
              </Field>
              </>}
              <button type="submit" className={button('signal', 'md', 'self-start')}>Continuar <ArrowRight aria-hidden="true" className="size-[18px]" /></button>
            </form>
          )}

          {open && step === 2 && (
            <form key="administrador" onSubmit={next} noValidate className={cn('flex flex-col gap-5', motion)}>
              <div>
                <h1 ref={heading} tabIndex={-1} className={stepTitle}>Quem vai administrar</h1>
                <p className="mt-1.5 text-base text-muted">{fixed ? 'Esta pessoa recebe o recibo. Quem já administra a empresa continua entrando com a conta de sempre.' : 'Esta pessoa entra com o e-mail e cria a senha no fim da compra.'}</p>
              </div>
              <Field id="campo-name" label="Nome completo" error={errors.name}>
                <input id="campo-name" value={name} onChange={event => { setName(event.target.value); clear('name'); }} autoComplete="name"
                  aria-invalid={!!errors.name} aria-describedby={described('name')} className={field} />
              </Field>
              <div className="grid gap-5 sm:grid-cols-[minmax(0,1.3fr)_minmax(0,1fr)]">
                <Field id="campo-email" label="E-mail de trabalho" error={errors.email}>
                  <input id="campo-email" type="email" value={email} onChange={event => { setEmail(event.target.value); clear('email'); }} autoComplete="email" spellCheck={false}
                    aria-invalid={!!errors.email} aria-describedby={described('email')} className={field} />
                </Field>
                <Field id="campo-phone" label="Celular (WhatsApp)" error={errors.phone}>
                  <input id="campo-phone" type="tel" inputMode="tel" value={phone} onChange={event => { setPhone(maskPhone(event.target.value)); clear('phone'); }} autoComplete="tel-national"
                    placeholder="(31) 99999-0000" aria-invalid={!!errors.phone} aria-describedby={described('phone')} className={field} />
                </Field>
              </div>
              <div className="flex flex-col gap-2">
                <label className="flex cursor-pointer items-start gap-3 text-[15px] leading-normal">
                  <input id="campo-terms" type="checkbox" checked={terms} onChange={event => { setTerms(event.target.checked); clear('terms'); }}
                    aria-invalid={!!errors.terms} aria-describedby={described('terms')} className="mt-0.5 size-5 shrink-0 accent-brand" />
                  <span>Li e aceito a <a href={privacyPage} target="_blank" rel="noopener noreferrer" className="font-bold text-brand underline underline-offset-4">política de privacidade</a> e os termos de uso da SIPAT Online.</span>
                </label>
                {errors.terms && <p id="campo-terms-erro" className={errorText}>{errors.terms}</p>}
              </div>
              <div className="flex flex-wrap gap-3">
                <button type="button" onClick={() => go(1, false)} className={button('outline')}><ArrowLeft aria-hidden="true" className="size-[18px]" />Voltar</button>
                <button type="submit" className={button('signal')}>Continuar <ArrowRight aria-hidden="true" className="size-[18px]" /></button>
              </div>
            </form>
          )}

          {open && step === 3 && (
            <PaymentChoice key="pagamento" renewal={fixed !== null} proposal={price.kind === 'proposal'} off={payments !== null && !payments.on}
              busy={placing || payments === null} error={refusal} plan={plan} people={count} ways={ways} way={way} onWay={setChosen}
              onBack={() => go(2, false)} onPay={() => void pay()} heading={heading} className={motion} />
          )}
        </main>

        <OrderSummary plan={plan} onPlan={setPlan} people={people} onPeople={setPeople} locked={placing} ways={ways} slow={way === 'boleto'}
          client={{ company: lookup.state === 'found' ? lookup.legal : company.trim(), cnpj, name: name.trim(), email: email.trim() }} />
      </div>
    </div>
  );
}
