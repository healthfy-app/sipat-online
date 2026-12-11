import { FileDown, LoaderCircle, Mail, X } from 'lucide-react';
import { useEffect, useId, useRef, useState } from 'react';
import { CompanyRecord, useCompanyRecord } from '../checkout/CompanyRecord';
import { Field } from '../checkout/Field';
import { button, field } from '../components/ui';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { isCnpj, isEmail, maskCnpj } from '../lib/forms';
import { mark } from '../lib/funnel';
import { bracketText, metal, priceOf, priceText, type PlanName } from '../plans';
import { save, send, type Sent } from './deliver';
import { register } from './register';
import { fileName, mailBody, mailSubject, makeQuote, noClient, validDays, type Client } from './quote';

/** The drawing of the PDF and jsPDF load apart from the page, when a dialog opens. */
const pdf = () => import('./pdf');

type Errors = { name?: string; email?: string; cnpj?: string };
type Result = Exclude<Sent, 'cancelled'> | 'saved' | 'failed' | null;

const done: Record<Exclude<Result, 'failed' | null>, string> = {
  saved: 'Pronto: o PDF está nos seus downloads.',
  shared: 'Pronto: o orçamento foi para o app que você escolheu.',
  mail: 'O PDF está nos seus downloads, e o seu programa de e-mail abre com a mensagem escrita: é só anexar o arquivo.',
};

/**
 * "Orçamento em PDF": the plan and the people chosen, the buyer's name and e-mail, the company if they want it on the
 * quote, and two ways out, the file or an e-mail. It opens from a plan of the home page and from the order of the
 * checkout, which fills in what the buyer already typed. The name and the e-mail come first and are required: SIPAT
 * Online gets each quote with who asked for it (register.ts, RAFA-0004). The funnel only counts the plan, the bracket and
 * where the quote came from: the dialog is ph-no-capture.
 */
export function QuoteDialog({ open, onClose, plan, people, client = noClient, from }: {
  open: boolean; onClose: () => void; plan: PlanName; people: number; client?: Client; from: 'planos' | 'compra';
}) {
  const ref = useRef<HTMLDialogElement>(null);
  const id = useId();
  const [data, setData] = useState<Client>(client);
  const companyTyped = useRef(false);
  const [errors, setErrors] = useState<Errors>({});
  const [busy, setBusy] = useState<'pdf' | 'mail' | null>(null);
  const [result, setResult] = useState<Result>(null);
  // the Receita's legal name goes on the quote, unless the buyer wrote one
  const lookup = useCompanyRecord(data.cnpj, legal => { if (!companyTyped.current) setData(current => ({ ...current, company: legal })); });

  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (open && !dialog.open) {
      setData(client);
      companyTyped.current = client.company.trim() !== '';
      setErrors({});
      setResult(null);
      dialog.showModal();
      mark('abriu_o_orcamento', { plano: plan, pessoas: people, origem: from });
      // the PDF's code starts loading now: on a phone the share sheet wants the click to be recent when the PDF is ready
      pdf().then(module => module.preload()).catch(() => undefined);
    }
    if (!open && dialog.open) dialog.close();
  }, [open]);

  const change = (key: keyof Client, value: string) => {
    if (key === 'company') companyTyped.current = value.trim() !== '';
    setData(current => ({ ...current, [key]: value }));
    if (key !== 'company') setErrors(current => ({ ...current, [key]: undefined }));
    setResult(null);
  };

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
    const quote = makeQuote(plan, people, data);
    if (!quote) return;
    setBusy(how);
    setResult(null);
    register(quote, how === 'pdf' ? 'pdf' : 'email', from);
    try {
      const { quotePdf } = await pdf();
      const file = new File([await quotePdf(quote)], fileName(quote), { type: 'application/pdf' });
      const detail = { plano: plan, pessoas: quote.top, origem: from };
      if (how === 'pdf') {
        save(file);
        setResult('saved');
        mark('baixou_o_orcamento', detail);
      } else {
        const sent = await send(file, mailSubject(quote), mailBody(quote));
        if (sent !== 'cancelled') {
          setResult(sent);
          mark('enviou_o_orcamento', { ...detail, jeito: sent === 'shared' ? 'app' : 'email' });
        }
      }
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
      className="ph-no-capture m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-[560px] overflow-y-auto rounded-[28px] bg-surface p-0 text-ink shadow-[0_40px_100px_-30px_rgba(7,26,22,0.6)] backdrop:bg-forest-950/60 backdrop:backdrop-blur-[2px] open:motion-safe:animate-dialog motion-safe:backdrop:animate-backdrop">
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
                maxLength={120} aria-invalid={!!errors.name} aria-describedby={described('name')} className={field} />
            </Field>
            <Field id={`${id}-email`} label="Seu e-mail" error={errors.email}>
              <input id={`${id}-email`} type="email" value={data.email} onChange={event => change('email', event.target.value)} autoComplete="email" spellCheck={false}
                required maxLength={200} aria-invalid={!!errors.email} aria-describedby={described('email')} className={field} />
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
              maxLength={200} className={field} />
          </Field>
        </fieldset>
        <div className="flex flex-col gap-3 sm:flex-row">
          <button type="submit" disabled={busy !== null} className={button('signal', 'md', 'sm:flex-1')}>
            {busy === 'pdf' ? spinner : <FileDown aria-hidden="true" className="size-[18px]" />}Baixar o PDF
          </button>
          <button type="button" onClick={() => void run('mail')} disabled={busy !== null} className={button('outline', 'md', 'sm:flex-1')}>
            {busy === 'mail' ? spinner : <Mail aria-hidden="true" className="size-[18px]" />}Enviar por e-mail
          </button>
        </div>
        <p role="status" className={cn('text-sm leading-relaxed', result === 'failed' ? 'font-semibold text-danger' : result ? 'font-semibold text-leaf' : 'text-muted')}>
          {result === 'failed'
            ? <>Não deu para gerar o PDF agora. Tente de novo ou <a href={whatsapp('Oi, quero um orçamento da SIPAT Online.')} target="_blank" rel="noopener noreferrer" className="underline underline-offset-4">fale com a gente no WhatsApp</a>.</>
            : result ? done[result] : 'O envio sai do seu próprio e-mail, com a mensagem já escrita e o PDF junto.'}
        </p>
        <p className="-mt-2 text-[13px] leading-relaxed text-muted">Seu nome e e-mail vão no orçamento e chegam à SIPAT Online, só para respondermos ao seu pedido.</p>
        <button type="button" onClick={onClose} aria-label="Fechar"
          className="absolute top-5 right-5 grid size-10 place-items-center rounded-full text-muted transition-[background-color,color,scale] duration-150 hover:bg-canvas hover:text-ink active:scale-[0.94] focus-visible:outline-2 focus-visible:outline-brand">
          <X aria-hidden="true" className="size-5" />
        </button>
      </form>
    </dialog>
  );
}
