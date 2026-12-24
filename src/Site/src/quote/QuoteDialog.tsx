import { ArrowRight, FileDown, Handshake, LoaderCircle, Mail, X } from 'lucide-react';
import { useEffect, useId, useRef, useState } from 'react';
import { CompanyRecord, useCompanyRecord } from '../checkout/CompanyRecord';
import { Field } from '../checkout/Field';
import { useBoleto } from '../checkout/ways';
import { button, field } from '../components/ui';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { isCnpj, isEmail, maskCnpj } from '../lib/forms';
import { bracketText, metal, priceOf, priceText, type PlanName } from '../plans';
import { save } from './deliver';
import { register } from './register';
import { reopened } from './reopened';
import { fileName, makeQuote, noClient, validDays, type Client, type Quote } from './quote';
import { limits } from '../lib/limits';

/** The drawing of the PDF and jsPDF load apart from the page, when a dialog opens. */
const pdf = () => import('./pdf');

type Errors = { name?: string; email?: string; cnpj?: string };
type Result = 'saved' | 'mail' | 'held' | 'unsent' | 'failed' | null;

/**
 * "Orçamento em PDF": the plan and the people chosen, the buyer's name and e-mail, the company if they want it on the
 * quote, and two ways out: the file in the downloads, or an e-mail from SIPAT Online to the buyer's own address with the
 * file attached and nothing downloaded. It opens from a plan of the home page and from the order of the checkout, which fills in what the buyer already typed. The name and the e-mail come first and are required: SIPAT
 * Online gets each quote with who asked for it (register.ts, RAFA-0004).
 */
export function QuoteDialog({ open, onClose, plan, people, client = noClient, from, onPartner }: {
  open: boolean; onClose: () => void; plan: PlanName; people: number; client?: Client; from: 'planos' | 'compra';
  /** Whoever makes quotes to sell to other companies is a reseller: the way to ask to be a partner, where the page has one. */
  onPartner?: () => void;
}) {
  const ref = useRef<HTMLDialogElement>(null);
  const boleto = useBoleto();
  const id = useId();
  const [data, setData] = useState<Client>(client);
  const companyTyped = useRef(false);
  const written = useRef(new Set<keyof Client>());
  // what the one who opens the dialog knew the time before
  const known = useRef(noClient);
  // the last whole CNPJ the company name in the field stood beside
  const namedFor = useRef('');
  const [errors, setErrors] = useState<Errors>({});
  const [busy, setBusy] = useState<'pdf' | 'mail' | null>(null);
  const [result, setResult] = useState<Result>(null);
  // the address the e-mail goes to, which the confirmation names so that a typo is seen. It is kept from the click: the
  // field is still open while the request is on its way, and may say something else when the answer comes
  const [sentTo, setSentTo] = useState('');
  // why the server did not take the e-mail, when it says
  const [whyUnsent, setWhyUnsent] = useState<string>();
  // the Receita's legal name goes on the quote, unless the buyer wrote one
  const lookup = useCompanyRecord(data.cnpj, legal => { if (!companyTyped.current) setData(current => ({ ...current, company: legal })); });

  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (open && !dialog.open) {
      const shown = reopened(data, client, known.current, written.current);
      known.current = client;
      // a name taken from where it was opened is no longer one typed here
      if (shown.company !== data.company) written.current.delete('company');
      if (isCnpj(shown.cnpj)) namedFor.current = shown.cnpj;
      setData(shown);
      // a name given or written by hand stays; one the Receita filled gives way to another CNPJ
      companyTyped.current = shown.company.trim() !== '' && (shown.company === client.company || written.current.has('company'));
      setErrors({});
      setResult(null);
      dialog.showModal();
      // the PDF's code starts loading now: on a phone the share sheet wants the click to be recent when the PDF is ready
      pdf().then(module => module.preload()).catch(() => undefined);
    }
    if (!open && dialog.open) dialog.close();
  }, [open]);

  const change = (key: keyof Client, value: string) => {
    if (key === 'company') companyTyped.current = value.trim() !== '';
    // a name not typed here goes with the CNPJ that was there: the Receita's takes its place, and none stays meanwhile
    const another = key === 'cnpj' && !written.current.has('company') && isCnpj(value) && namedFor.current !== '' && value !== namedFor.current;
    if (key === 'cnpj' && !written.current.has('company')) companyTyped.current = false;
    if (key === 'cnpj' && isCnpj(value)) namedFor.current = value;
    written.current.add(key);
    setData(current => ({ ...current, [key]: value, ...(another ? { company: '' } : {}) }));
    if (key !== 'company') setErrors(current => ({ ...current, [key]: undefined }));
    setResult(null);
  };

  const download = async (quote: Quote) => {
    const { quotePdf } = await pdf();
    save(new File([await quotePdf(quote)], fileName(quote), { type: 'application/pdf' }));
    setResult('saved');
  };
  // the quote whose e-mail did not leave: its PDF is offered without telling SIPAT Online of it a second time
  const held = useRef<Quote | null>(null);

  const run = async (how: 'pdf' | 'mail') => {
    if (busy) return;
    const found: Errors = {
      name: data.name.trim() ? undefined : 'Escreva o seu nome.',
      email: !data.email.trim() ? 'Escreva o seu e-mail.' : !isEmail(data.email) ? 'Confira o e-mail.' : undefined,
      cnpj: data.cnpj.trim() && !isCnpj(data.cnpj) ? 'Confira o CNPJ, ou deixe em branco.' : undefined,
    };
    setErrors(found);
    const first = (['name', 'email', 'cnpj'] as const).find(key => found[key]);
    if (first) {
      document.getElementById(`${id}-${first}`)?.focus();
      return;
    }
    const quote = makeQuote(plan, people, data, boleto);
    if (!quote) return;
    setBusy(how);
    setResult(null);
    setSentTo(data.email.trim());
    const registered = register(quote, how === 'pdf' ? 'pdf' : 'email', from);
    try {
      if (how === 'mail') {
        // the platform draws the PDF and sends it: the buyer is told only once it took the request
        const { ok, held: kept, detail } = await registered;
        setWhyUnsent(detail);
        held.current = quote;
        setResult(!ok ? 'unsent' : kept ? 'held' : 'mail');
        return;
      }
      await download(quote);
    } catch {
      setResult('failed');
    } finally {
      setBusy(null);
    }
  };

  const described = (key: keyof Errors) => (errors[key] ? `${id}-${key}-erro` : undefined);
  const spinner = <LoaderCircle aria-hidden="true" className="size-[18px] motion-safe:animate-spin" />;

  return (
    <dialog ref={ref} aria-labelledby={`${id}-title`} onClose={onClose} onClick={event => { if (event.target === event.currentTarget) onClose(); }}
      className="m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-[560px] overflow-y-auto rounded-[28px] bg-surface p-0 text-ink shadow-[0_40px_100px_-30px_--alpha(var(--color-forest-950)/60%)] backdrop:bg-forest-950/60 backdrop:backdrop-blur-[2px] open:motion-safe:animate-dialog motion-safe:backdrop:animate-backdrop">
      <form onSubmit={event => { event.preventDefault(); void run('pdf'); }} noValidate className="relative flex flex-col gap-5 p-6 sm:p-8">
        <div className="flex flex-col gap-2 pr-10">
          <h2 id={`${id}-title`} className="font-display text-[28px] font-extrabold leading-tight tracking-[-0.02em]">Orçamento em PDF</h2>
          <p className="text-[15px] leading-relaxed text-muted">Para levar à aprovação da empresa: o valor, o que está incluído e as condições, válido por {validDays} dias.</p>
        </div>
        <div className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2 rounded-[18px] bg-canvas px-4.5 py-3.5">
          <span className="flex flex-wrap items-center gap-2.5">
            <span className={cn('rounded-full px-3 py-1 text-sm font-extrabold', metal[plan])}>{plan}</span>
            <span className="text-[15px] font-semibold">{bracketText(people)}</span>
          </span>
          <strong className="font-display text-2xl font-extrabold tracking-[-0.02em]">{priceText(priceOf(plan, people))}</strong>
        </div>
        <fieldset className="flex flex-col gap-4">
          <legend className="mb-4 text-[15px] font-extrabold">Seus dados</legend>
          <div className="grid gap-4 sm:grid-cols-2">
            <Field id={`${id}-name`} label="Seu nome" error={errors.name}>
              <input id={`${id}-name`} value={data.name} onChange={event => change('name', event.target.value)} autoComplete="name" required
                maxLength={limits.name} aria-invalid={!!errors.name} aria-describedby={described('name')} className={field} />
            </Field>
            <Field id={`${id}-email`} label="Seu e-mail" error={errors.email}>
              <input id={`${id}-email`} type="email" value={data.email} onChange={event => change('email', event.target.value)} autoComplete="email" spellCheck={false}
                required maxLength={limits.email} aria-invalid={!!errors.email} aria-describedby={described('email')} className={field} />
            </Field>
          </div>
        </fieldset>
        <fieldset className="flex flex-col gap-4">
          <legend className="mb-4 text-[15px] font-extrabold">Sua empresa no orçamento <span className="font-semibold text-muted">(se quiser)</span></legend>
          <Field id={`${id}-cnpj`} label="CNPJ" error={errors.cnpj}>
            <input id={`${id}-cnpj`} value={data.cnpj} onChange={event => change('cnpj', maskCnpj(event.target.value))} placeholder="00.000.000/0000-00"
              autoComplete="off" autoCapitalize="characters" spellCheck={false} aria-invalid={!!errors.cnpj} aria-describedby={described('cnpj')} className={field} />
            <CompanyRecord lookup={lookup} />
          </Field>
          <Field id={`${id}-company`} label="Empresa">
            <input id={`${id}-company`} value={data.company} onChange={event => change('company', event.target.value)} autoComplete="organization"
              maxLength={limits.quoteCompany} className={field} />
          </Field>
        </fieldset>
        <div className="flex flex-col gap-3 sm:flex-row">
          <button type="submit" disabled={busy !== null} className={button('signal', 'md', 'sm:flex-1')}>
            {busy === 'pdf' ? spinner : <FileDown aria-hidden="true" className="size-[18px]" />}Baixar o PDF
          </button>
          <button type="button" onClick={() => void run('mail')} disabled={busy !== null} className={button('outline', 'md', 'sm:flex-1')}>
            {busy === 'mail' ? spinner : <Mail aria-hidden="true" className="size-[18px]" />}Receber por e-mail
          </button>
        </div>
        <p role="status" className={cn('text-sm leading-relaxed', result === 'failed' || result === 'unsent' || result === 'held' ? 'font-semibold text-danger' : result ? 'font-semibold text-leaf' : 'text-muted')}>
          {result === 'failed'
            ? <>Não deu para gerar o PDF agora. Tente de novo ou <a href={whatsapp('Oi, quero um orçamento da SIPAT Online.')} target="_blank" rel="noopener noreferrer" className="underline underline-offset-4">fale com a gente no WhatsApp</a>.</>
            : result === 'unsent' ? whyUnsent ?? 'Não deu para enviar o e-mail agora. Tente de novo daqui a pouco, ou baixe o PDF.'
            : result === 'held' ? <>Recebemos o seu pedido, mas o e-mail não saiu agora. <button type="button" onClick={() => { if (held.current) download(held.current).catch(() => setResult('failed')); }} className="cursor-pointer underline underline-offset-4">Baixar o PDF</button></>
            : result === 'mail' ? <>Pronto: o orçamento, com o PDF em anexo, vai para <span className="break-words">{sentTo}</span> e chega em instantes.</>
            : result === 'saved' ? 'Pronto: o PDF está nos seus downloads.'
            : 'Por e-mail, o PDF chega em anexo no endereço acima, pronto para encaminhar a quem aprova a compra.'}
        </p>
        <p className="-mt-2 text-[13px] leading-relaxed text-muted">Seu nome e e-mail vão no orçamento e chegam à SIPAT Online, só para respondermos ao seu pedido.</p>
        {onPartner && (
          <button type="button" onClick={onPartner}
            className="group flex cursor-pointer items-center gap-3.5 rounded-[18px] bg-forest-900 p-4 text-left text-white transition-[background-color,scale] duration-150 hover:bg-forest-800 active:scale-[0.99] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand">
            <span className="grid size-11 shrink-0 place-items-center rounded-2xl bg-signal text-forest-900"><Handshake aria-hidden="true" className="size-[22px]" /></span>
            <span className="flex min-w-0 flex-1 flex-col gap-0.5">
              <span className="text-[15px] font-extrabold">O orçamento é para um cliente seu?</span>
              <span className="text-[13px] leading-relaxed text-moss-125">Seja parceiro revendedor: tabela de revenda e portal com a sua marca, sem custo. A SIPAT Online aprova cada parceiro.</span>
            </span>
            <ArrowRight aria-hidden="true" className="size-5 shrink-0 text-signal transition-[translate] duration-200 group-hover:translate-x-0.5" />
          </button>
        )}
        <button type="button" onClick={onClose} aria-label="Fechar"
          className="absolute top-5 right-5 grid size-10 place-items-center rounded-full text-muted transition-[background-color,color,scale] duration-150 hover:bg-canvas hover:text-ink active:scale-[0.94] focus-visible:outline-2 focus-visible:outline-brand">
          <X aria-hidden="true" className="size-5" />
        </button>
      </form>
    </dialog>
  );
}
