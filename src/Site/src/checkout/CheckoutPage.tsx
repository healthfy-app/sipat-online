import { ArrowLeft, ArrowRight, Check, Copy, CreditCard, FileText, Info, LoaderCircle, MessageCircle, QrCode, ShieldCheck, TriangleAlert } from 'lucide-react';
import { useEffect, useRef, useState, type FormEvent, type ReactNode, type RefObject } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { Logo } from '../components/Logo';
import { ThemeToggle } from '../components/ThemeToggle';
import { button, errorText, field } from '../components/ui';
import { isKey, keyFrom, portalAddress, portalDomain, privacyAddress, reservedKeys } from '../lib/address';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { cnpjKey, displayName, isCnpj, isEmail, isPhone, maskCnpj, maskPhone } from '../lib/forms';
import { mark } from '../lib/funnel';
import { isPlanName, largest, peopleFrom, priceOf, type PlanName } from '../plans';
import { AccessEmail } from './AccessEmail';
import { OrderSummary } from './OrderSummary';
import { demonstration, startPayment, type Charge, type Method } from './payment';
import { PixCode } from './PixCode';

type Step = 1 | 2 | 3 | 'pay' | 'done';
type Errors = Partial<Record<'cnpj' | 'company' | 'key' | 'name' | 'email' | 'phone' | 'terms', string>>;
type Lookup = { state: 'idle' } | { state: 'loading' } | { state: 'failed' } | { state: 'found'; legal: string; status: string };

const methods: { id: Method; label: string; note: string; action: string; icon: typeof QrCode }[] = [
  { id: 'pix', label: 'Pix', note: 'Aprovado na hora', action: 'Pagar com Pix', icon: QrCode },
  { id: 'card', label: 'Cartão de crédito', note: 'Aprovado na hora, à vista ou parcelado', action: 'Ir para o pagamento', icon: CreditCard },
  { id: 'boleto', label: 'Boleto', note: 'Libera quando o banco confirmar', action: 'Gerar boleto', icon: FileText },
];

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
  const [lookup, setLookup] = useState<Lookup>({ state: 'idle' });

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

  // The Receita's record of the company, once the CNPJ adds up: its legal name, its situation and a name to start from.
  useEffect(() => {
    if (!isCnpj(cnpj)) { setLookup({ state: 'idle' }); return; }
    const controller = new AbortController();
    setLookup({ state: 'loading' });
    fetch(`https://brasilapi.com.br/api/cnpj/v1/${cnpjKey(cnpj)}`, { signal: controller.signal })
      .then(response => (response.ok ? response.json() : Promise.reject(new Error(String(response.status)))))
      .then((record: { razao_social?: string; nome_fantasia?: string | null; descricao_situacao_cadastral?: string }) => {
        const legal = record.razao_social?.trim();
        if (!legal) throw new Error('sem razão social');
        setLookup({ state: 'found', legal, status: (record.descricao_situacao_cadastral ?? '').trim().toUpperCase() });
        if (!companyTyped.current) setCompany(displayName(legal, record.nome_fantasia ?? null));
      })
      .catch(() => { if (!controller.signal.aborted) setLookup({ state: 'failed' }); });
    return () => controller.abort();
  }, [cnpj]);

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
  const chosen = methods.find(item => item.id === method)!;
  const motion = forward ? 'motion-safe:animate-step-next' : 'motion-safe:animate-step-back';
  const title = 'font-display text-[clamp(1.875rem,4vw,2.25rem)] font-extrabold leading-tight tracking-[-0.02em] outline-none';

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
                <h1 ref={heading} tabIndex={-1} className={title}>Sua empresa</h1>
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
                <h1 ref={heading} tabIndex={-1} className={title}>Quem vai administrar</h1>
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
            <div key="pagamento" className={cn('flex flex-col gap-5', motion)}>
              <div>
                <h1 ref={heading} tabIndex={-1} className={title}>Como prefere pagar?</h1>
                <p className="mt-1.5 text-base text-muted">O acesso é criado assim que o pagamento for aprovado.</p>
              </div>
              <div role="radiogroup" aria-label="Forma de pagamento" className="grid gap-3 sm:grid-cols-3">
                {methods.map(item => (
                  <button key={item.id} type="button" role="radio" aria-checked={item.id === method} onClick={() => setMethod(item.id)}
                    className="flex flex-col gap-2 rounded-[20px] bg-surface p-4.5 text-left inset-ring inset-ring-line-strong transition-[scale,background-color,box-shadow] duration-200 hover:bg-canvas active:scale-[0.98] aria-checked:bg-mint-50 aria-checked:inset-ring-2 aria-checked:inset-ring-brand focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand">
                    <item.icon aria-hidden="true" className="size-6 text-brand" />
                    <span className="text-[17px] font-extrabold">{item.label}</span>
                    <span className="text-sm leading-snug text-muted">{item.note}</span>
                  </button>
                ))}
              </div>
              {proposal && (
                <p className="flex items-start gap-2.5 rounded-2xl bg-signal-soft p-4 text-sm font-semibold text-signal-ink">
                  <Info aria-hidden="true" className="mt-px size-[18px] shrink-0" />Acima de {largest} pessoas o preço é sob proposta. Fale com a gente e montamos a da sua empresa.
                </p>
              )}
              <div className="flex flex-wrap gap-3">
                <button type="button" onClick={() => go(2, false)} className={button('outline')}><ArrowLeft aria-hidden="true" className="size-[18px]" />Voltar</button>
                {proposal
                  ? <a href={whatsapp(`Oi, somos ${count.toLocaleString('pt-BR')} pessoas e queremos uma proposta do plano ${plan}.`)} target="_blank" rel="noopener noreferrer" onClick={() => mark('pediu_a_proposta', { plano: plan, pessoas: count })} className={button('signal')}><MessageCircle aria-hidden="true" className="size-[18px]" />Pedir a proposta</a>
                  : <button type="button" onClick={pay} className={button('signal')}>{chosen.action} <ArrowRight aria-hidden="true" className="size-[18px]" /></button>}
              </div>
            </div>
          )}

          {step === 'pay' && (
            <div key="pagando" className={cn('flex flex-col gap-6', motion)}>
              {!charge ? (
                <div className="flex min-h-[260px] flex-col items-center justify-center gap-4 text-center" role="status">
                  <LoaderCircle aria-hidden="true" className="size-9 text-brand motion-safe:animate-spin" />
                  <h1 ref={heading} tabIndex={-1} className="text-xl font-extrabold outline-none">{method === 'pix' ? 'Gerando o Pix…' : method === 'boleto' ? 'Gerando o boleto…' : 'Abrindo o pagamento…'}</h1>
                </div>
              ) : (
                <>
                  {method === 'pix' && (
                    <div className="flex flex-wrap items-center gap-7 motion-safe:animate-fade">
                      <div className="rounded-[20px] p-3 inset-ring inset-ring-line-strong"><PixCode /></div>
                      <div className="flex min-w-0 flex-[1_1_280px] flex-col gap-3">
                        <h1 ref={heading} tabIndex={-1} className={title}>Pague com Pix</h1>
                        <p className="text-base leading-relaxed text-muted">Abra o app do banco, escolha Pix e leia o QR Code, ou copie o código.</p>
                        <div className="flex flex-wrap gap-2">
                          <input readOnly value={charge.pixCode} aria-label="Código Pix" onFocus={event => event.target.select()} className={cn(field, 'h-12 flex-[1_1_200px] font-mono text-sm')} />
                          <button type="button" onClick={copy} className={button('outline', 'sm', 'h-12')}>
                            {copied ? <><Check aria-hidden="true" className="size-[18px] text-brand" />Copiado</> : <><Copy aria-hidden="true" className="size-[18px]" />Copiar código</>}
                          </button>
                        </div>
                        <p className="inline-flex items-center gap-2.5 text-[15px] font-bold">
                          <span className="size-2.5 rounded-full bg-signal-deep motion-safe:animate-pulse-dot" />Aguardando o pagamento · o código vale {charge.minutes} minutos
                        </p>
                      </div>
                    </div>
                  )}
                  {method === 'card' && (
                    <div className="motion-safe:animate-fade">
                      <h1 ref={heading} tabIndex={-1} className={title}>Pagamento com cartão</h1>
                      <p className="mt-2 text-base leading-relaxed text-muted">Você termina na página segura do parceiro de pagamentos. A SIPAT Online não guarda os dados do cartão.</p>
                    </div>
                  )}
                  {method === 'boleto' && (
                    <div className="motion-safe:animate-fade">
                      <h1 ref={heading} tabIndex={-1} className={title}>Boleto gerado</h1>
                      <p className="mt-2 text-base leading-relaxed text-muted">O boleto também vai para <strong className="ph-no-capture text-ink">{email.trim()}</strong>. O acesso é criado quando o banco confirmar o pagamento.</p>
                    </div>
                  )}
                  {demonstration && (
                    <div className="flex flex-wrap items-center gap-4 rounded-[20px] border-[1.5px] border-dashed border-line-strong p-4">
                      <p className="flex-[1_1_240px] text-sm text-muted">Demonstração: na compra de verdade, este passo acontece sozinho quando o banco avisa que o pagamento entrou.</p>
                      <button type="button" onClick={approve} className={button('dark', 'sm', 'h-12')}>Simular pagamento aprovado</button>
                    </div>
                  )}
                  <button type="button" onClick={() => { attempt.current++; go(3, false); }} className="self-start rounded-lg text-[15px] font-bold text-brand underline underline-offset-4 hover:text-ink focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand">
                    Trocar a forma de pagamento
                  </button>
                </>
              )}
            </div>
          )}

          {step === 'done' && (
            <Done company={company.trim()} address={`${address}.${portalDomain()}`} email={email.trim()} onRestart={restart} onMail={() => setMailOpen(true)} heading={heading} portal={portalAddress(address)} />
          )}
        </main>

        <OrderSummary plan={plan} onPlan={setPlan} people={people} onPeople={setPeople} locked={step === 'pay' || step === 'done'} paid={step === 'done'} />
      </div>

      <AccessEmail open={mailOpen} onClose={() => setMailOpen(false)}
        access={{ company: company.trim(), address: `${address}.${portalDomain()}`, name, email: email.trim(), plan, people: count, method }} />
    </div>
  );
}

function Field({ id, label, error, hint, children }: { id: string; label: string; error?: string; hint?: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-2">
      <label htmlFor={id} className="text-sm font-bold">{label}</label>
      {children}
      {error
        ? <p id={`${id}-erro`} className={errorText}>{error}</p>
        : hint && <p id={`${id}-dica`} className="text-[13px] text-muted">{hint}</p>}
    </div>
  );
}

/** What the Receita says about the CNPJ, while it is asked and after. A failure does not stop the purchase. */
function CompanyRecord({ lookup }: { lookup: Lookup }) {
  if (lookup.state === 'idle') return null;
  if (lookup.state === 'loading') {
    return <p role="status" className="flex items-center gap-2 text-sm font-semibold text-muted"><LoaderCircle aria-hidden="true" className="size-4 motion-safe:animate-spin" />Buscando na Receita…</p>;
  }
  if (lookup.state === 'failed') {
    return <p role="status" className="text-sm text-muted motion-safe:animate-caption">Não conseguimos consultar a Receita agora. Pode seguir: confira o nome abaixo.</p>;
  }
  const active = lookup.status === 'ATIVA';
  return (
    <div role="status" className="flex flex-col gap-2 motion-safe:animate-caption">
      <p className="flex items-start gap-2.5 rounded-[14px] bg-mint-50 px-3.5 py-3 text-sm font-semibold text-leaf">
        <Check aria-hidden="true" className="mt-px size-[18px] shrink-0" />
        <span className="ph-no-capture">Encontramos: {lookup.legal}{lookup.status && ` · situação ${lookup.status.toLowerCase()}`}</span>
      </p>
      {!active && lookup.status && (
        <p className="flex items-start gap-2.5 rounded-[14px] bg-signal-soft px-3.5 py-3 text-sm font-semibold text-signal-ink">
          <TriangleAlert aria-hidden="true" className="mt-px size-[18px] shrink-0" />Na Receita, este CNPJ está como {lookup.status.toLowerCase()}. Confira antes de seguir.
        </p>
      )}
    </div>
  );
}

function Done({ company, address, email, portal, onRestart, onMail, heading }:
  { company: string; address: string; email: string; portal: string; onRestart: () => void; onMail: () => void; heading: RefObject<HTMLHeadingElement | null> }) {
  const row = 'flex flex-wrap justify-between gap-x-4 gap-y-1 border-b border-line py-3.5 last:border-b-0';
  return (
    <div className="flex flex-col gap-6">
      <div className="relative size-[76px]">
        <span className="absolute inset-0 rounded-full border-[3px] border-brand opacity-0 motion-safe:animate-ring" />
        <span className="absolute inset-0 grid place-items-center rounded-full bg-brand text-white motion-safe:animate-pop dark:text-forest-950"><Check aria-hidden="true" className="size-9" /></span>
      </div>
      <div className="motion-safe:animate-step-next">
        <h1 ref={heading} tabIndex={-1} className="ph-no-capture font-display text-[clamp(2rem,4.4vw,2.5rem)] font-extrabold leading-[1.05] tracking-[-0.025em] text-balance outline-none">Pronto! A SIPAT da {company} está no ar.</h1>
        <p className="mt-2.5 text-[17px] leading-relaxed text-muted">Mandamos o acesso para <strong className="ph-no-capture text-ink">{email}</strong>. Se não aparecer em alguns minutos, olhe o spam.</p>
      </div>
      <div className="ph-no-capture rounded-[22px] bg-canvas px-5 py-1.5 motion-safe:animate-step-next" style={{ animationDelay: '80ms' }}>
        <div className={row}><span className="font-semibold text-muted">Endereço</span><strong className="break-all text-brand">{address}</strong></div>
        <div className={row}><span className="font-semibold text-muted">Usuário</span><strong className="break-all">{email}</strong></div>
        <div className={row}><span className="font-semibold text-muted">Senha</span><strong>temporária, no e-mail</strong></div>
      </div>
      <p className="-mt-2 text-sm text-muted">Na primeira vez, o endereço pode levar até 10 minutos para abrir.</p>
      {demonstration && (
        <p className="flex items-start gap-2.5 rounded-2xl border-[1.5px] border-dashed border-line-strong p-4 text-sm text-muted">
          <Info aria-hidden="true" className="mt-px size-[18px] shrink-0" />Demonstração: nenhum portal foi criado e nenhum e-mail foi enviado. Veja abaixo o e-mail que chegaria.
        </p>
      )}
      <div className="flex flex-wrap gap-3">
        {!demonstration && <a href={portal} className={button('signal')}>Entrar agora <ArrowRight aria-hidden="true" className="size-[18px]" /></a>}
        <button type="button" onClick={onMail} className={button(demonstration ? 'signal' : 'outline')}>Ver o e-mail que chegou</button>
        {demonstration && <button type="button" onClick={onRestart} className={button('outline')}>Recomeçar</button>}
      </div>
      <div>
        <h2 className="mb-3 text-lg font-extrabold">Próximos passos</h2>
        <ol className="flex list-decimal flex-col gap-2 pl-5 text-base leading-relaxed text-ink-soft marker:font-bold marker:text-brand">
          <li>Entre com o usuário e a senha do e-mail e troque a senha.</li>
          <li>Use um treinamento pronto ou monte a sua semana.</li>
          <li>Cadastre as pessoas pela planilha do RH.</li>
          <li>Publique e acompanhe quem está em dia na Visão geral.</li>
        </ol>
      </div>
    </div>
  );
}
