import { ArrowLeft, ArrowRight, Check, Info, ShieldCheck } from 'lucide-react';
import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { Logo } from '../components/Logo';
import { ThemeToggle } from '../components/ThemeToggle';
import { button, errorText, field, stepTitle } from '../components/ui';
import { isKey, keyFrom, portalAddress, portalDomain, privacyAddress, reservedKeys } from '../lib/address';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { cnpjKey, displayName, isCnpj, isEmail, isPhone, maskCnpj, maskPhone } from '../lib/forms';
import { mark } from '../lib/funnel';
import { isPlanName, peopleFrom, priceOf, type PlanName } from '../plans';
import { AccessEmail } from './AccessEmail';
import { Charging } from './Charging';
import { CompanyRecord, useCompanyRecord } from './CompanyRecord';
import { Done } from './Done';
import { Field } from './Field';
import { OrderSummary } from './OrderSummary';
import { PaymentChoice } from './PaymentChoice';
import { demonstration, startPayment, type Charge, type Method } from './payment';

type Step = 1 | 2 | 3 | 'pay' | 'done';
type Errors = Partial<Record<'cnpj' | 'company' | 'key' | 'name' | 'email' | 'phone' | 'terms', string>>;

const stepNames = ['Empresa', 'Administrador', 'Pagamento'];

/** The names a field and a way to pay go by in the funnel (lib/funnel.ts). */
const fieldNames: Record<keyof Errors, string> = {
  cnpj: 'cnpj', company: 'nome_da_empresa', key: 'endereco_do_portal', name: 'nome', email: 'email', phone: 'celular', terms: 'politica_de_privacidade',
};
const methodNames: Record<Method, string> = { pix: 'pix', card: 'cartao', boleto: 'boleto' };

/** The purchase, in three steps and a payment, beside the order. It starts from the plan and people the home page chose. */
export default function CheckoutPage() {
  const [params] = useSearchParams();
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

  const [method, setMethod] = useState<Method>('pix');
  const [charge, setCharge] = useState<Charge | null>(null);
  const [copied, setCopied] = useState(false);
  const [mailOpen, setMailOpen] = useState(false);
  const attempt = useRef(0);
  const heading = useRef<HTMLHeadingElement>(null);
  const panel = useRef<HTMLElement>(null);
  const firstStep = useRef(true);

  const address = keyTyped ? key : keyFrom(company);
  const count = peopleFrom(people);
  const proposal = priceOf(plan, count).kind === 'proposal';
  const current = step === 'pay' ? 3 : step === 'done' ? 4 : step;

  // the page arrives once: its title, and the purchase counted as opened, with the plan and the people it came with
  useEffect(() => {
    document.title = 'Contratar · SIPAT Online';
    mark('abriu_a_compra', { plano: plan, pessoas: count, veio_dos_planos: isPlanName(fromHome) });
  }, []);

  // Each new step is announced by its heading, and brought into view on a phone where the form starts above the screen.
  useEffect(() => {
    if (firstStep.current) { firstStep.current = false; return; }
    heading.current?.focus({ preventScroll: true });
    if (panel.current && panel.current.getBoundingClientRect().top < 0) panel.current.scrollIntoView({ block: 'start' });
  }, [step, charge]);

  const go = (next: Step, ahead: boolean) => { setForward(ahead); setErrors({}); setStep(next); };

  const check = (): Errors => {
    const found: Errors = {};
    if (step === 1) {
      if (!isCnpj(cnpj)) found.cnpj = 'Confira o CNPJ: são 14 caracteres, e os dois últimos são os dígitos que conferem o número.';
      if (!company.trim()) found.company = 'Digite o nome da empresa.';
      if (!isKey(address)) found.key = reservedKeys.includes(address) ? 'Esse endereço é da própria plataforma. Escolha outro.' : 'Use letras, números e hífen, sem hífen no começo ou no fim.';
    }
    if (step === 2) {
      if (name.trim().length < 2) found.name = 'Digite o nome de quem vai administrar.';
      if (!isEmail(email)) found.email = 'Confira o e-mail: é para ele que vai o acesso.';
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
      mark('campo_com_erro', { etapa: step === 1 ? 'empresa' : 'administrador', campos: (Object.keys(found) as (keyof Errors)[]).map(item => fieldNames[item]) });
      const first = (['cnpj', 'company', 'key', 'name', 'email', 'phone', 'terms'] as const).find(item => found[item]);
      if (first) document.getElementById(`campo-${first}`)?.focus();
      return;
    }
    mark(step === 1 ? 'preencheu_a_empresa' : 'preencheu_o_administrador', { plano: plan, pessoas: count });
    go(step === 1 ? 2 : 3, true);
  };

  const pay = () => {
    const mine = ++attempt.current;
    setCharge(null);
    setCopied(false);
    mark('gerou_o_pagamento', { plano: plan, pessoas: count, forma: methodNames[method] });
    go('pay', true);
    void startPayment({ plan, people: count, cnpj: cnpjKey(cnpj), company: company.trim(), key: address, name: name.trim(), email: email.trim(), phone, method })
      .then(result => { if (mine === attempt.current) setCharge(result); });
  };

  // here the visitor approves the payment by hand; once the payment is real, the server counts it when the bank confirms
  const approve = () => {
    mark('concluiu_a_compra', { plano: plan, pessoas: count, forma: methodNames[method], demonstracao: demonstration });
    go('done', true);
  };

  const copy = () => {
    if (!charge) return;
    navigator.clipboard?.writeText(charge.pixCode).then(() => setCopied(true), () => setCopied(false));
  };

  const restart = () => {
    attempt.current++;
    setCnpj(''); setCompany(''); companyTyped.current = false; setKey(''); setKeyTyped(false);
    setName(''); setEmail(''); setPhone(''); setTerms(false); setMethod('pix'); setCharge(null);
    go(1, false);
  };

  const clear = (field: keyof Errors) => setErrors(current => (current[field] ? { ...current, [field]: undefined } : current));
  const described = (field: keyof Errors, hint?: boolean) => (errors[field] ? `campo-${field}-erro` : hint ? `campo-${field}-dica` : undefined);
  const motion = forward ? 'motion-safe:animate-step-next' : 'motion-safe:animate-step-back';

  return (
    <div className="min-h-dvh bg-canvas">
      <header className="border-b border-hairline bg-surface">
        <div className="mx-auto flex max-w-[1180px] flex-wrap items-center gap-x-5 gap-y-2 px-5 py-3.5 sm:px-8">
          <Link to="/" aria-label="SIPAT Online, voltar para o início" className="mr-auto rounded-xl focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand"><Logo /></Link>
          <span className="inline-flex items-center gap-2 text-sm font-bold text-brand"><ShieldCheck aria-hidden="true" className="size-[18px]" />Compra segura</span>
          <a href={whatsapp('Oi, preciso de ajuda para contratar a SIPAT Online.')} target="_blank" rel="noopener noreferrer" className="text-sm font-bold text-brand underline-offset-4 hover:underline">Ajuda no WhatsApp</a>
          <ThemeToggle className="size-10" />
        </div>
      </header>
      {demonstration && (
        <div className="bg-signal-soft text-signal-ink">
          <p className="mx-auto flex max-w-[1180px] items-center gap-2 px-5 py-2.5 text-sm font-semibold sm:px-8">
            <Info aria-hidden="true" className="size-4 shrink-0" />Demonstração: nenhum pagamento é cobrado e nenhum portal é criado.
          </p>
        </div>
      )}

      <div className="mx-auto grid max-w-[1180px] items-start gap-6 px-5 pt-8 pb-16 sm:px-8 sm:pt-10 lg:grid-cols-[minmax(0,1fr)_360px]">
        <main ref={panel} className="flex min-w-0 scroll-mt-4 flex-col gap-7 rounded-[28px] bg-surface p-6 sm:p-9">
          {step !== 'done' && (
            <ol aria-label="Etapas da compra" className="flex flex-wrap gap-2.5">
              {stepNames.map((label, index) => {
                const number = index + 1;
                const now = number === current;
                const done = number < current;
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
            </ol>
          )}

          {step === 1 && (
            <form key="empresa" onSubmit={next} noValidate className={cn('flex flex-col gap-5', motion)}>
              <div>
                <h1 ref={heading} tabIndex={-1} className={stepTitle}>Sua empresa</h1>
                <p className="mt-1.5 text-base text-muted">Com o CNPJ a gente preenche o resto.</p>
              </div>
              <Field id="campo-cnpj" label="CNPJ" error={errors.cnpj}>
                <input id="campo-cnpj" value={cnpj} onChange={event => { setCnpj(maskCnpj(event.target.value)); clear('cnpj'); }} placeholder="00.000.000/0000-00"
                  autoComplete="off" autoCapitalize="characters" spellCheck={false} aria-invalid={!!errors.cnpj} aria-describedby={described('cnpj')} className={field} />
                <CompanyRecord lookup={lookup} />
              </Field>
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
              <button type="submit" className={button('signal', 'md', 'self-start')}>Continuar <ArrowRight aria-hidden="true" className="size-[18px]" /></button>
            </form>
          )}

          {step === 2 && (
            <form key="administrador" onSubmit={next} noValidate className={cn('flex flex-col gap-5', motion)}>
              <div>
                <h1 ref={heading} tabIndex={-1} className={stepTitle}>Quem vai administrar</h1>
                <p className="mt-1.5 text-base text-muted">É para este e-mail que mandamos o link, o usuário e a senha.</p>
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
                  <span>Li e aceito a <a href={privacyAddress()} target="_blank" rel="noopener noreferrer" className="font-bold text-brand underline underline-offset-4">política de privacidade</a> e os termos de uso da SIPAT Online.</span>
                </label>
                {errors.terms && <p id="campo-terms-erro" className={errorText}>{errors.terms}</p>}
              </div>
              <div className="flex flex-wrap gap-3">
                <button type="button" onClick={() => go(1, false)} className={button('outline')}><ArrowLeft aria-hidden="true" className="size-[18px]" />Voltar</button>
                <button type="submit" className={button('signal')}>Continuar <ArrowRight aria-hidden="true" className="size-[18px]" /></button>
              </div>
            </form>
          )}

          {step === 3 && (
            <PaymentChoice key="pagamento" method={method} onMethod={setMethod} proposal={proposal} plan={plan} people={count}
              onBack={() => go(2, false)} onPay={pay} heading={heading} className={motion} />
          )}

          {step === 'pay' && (
            <Charging key="pagando" method={method} charge={charge} email={email.trim()} copied={copied} onCopy={copy} onApprove={approve}
              onChange={() => { attempt.current++; go(3, false); }} heading={heading} className={motion} />
          )}

          {step === 'done' && (
            <Done company={company.trim()} address={`${address}.${portalDomain()}`} email={email.trim()} onRestart={restart} onMail={() => setMailOpen(true)} heading={heading} portal={portalAddress(address)} />
          )}
        </main>

        <OrderSummary plan={plan} onPlan={setPlan} people={people} onPeople={setPeople} locked={step === 'pay' || step === 'done'} paid={step === 'done'}
          client={{ company: lookup.state === 'found' ? lookup.legal : company.trim(), cnpj, name: name.trim(), email: email.trim() }} />
      </div>

      <AccessEmail open={mailOpen} onClose={() => setMailOpen(false)}
        access={{ company: company.trim(), address: `${address}.${portalDomain()}`, name, email: email.trim(), plan, people: count, method }} />
    </div>
  );
}
