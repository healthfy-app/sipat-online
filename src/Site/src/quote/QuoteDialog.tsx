import { FileDown, LoaderCircle, Mail, X } from 'lucide-react';
import { useId } from 'react';
import { CompanyRecord } from '../checkout/CompanyRecord';
import { Field } from '../checkout/Field';
import { useBoleto } from '../checkout/ways';
import { button, field } from '../components/ui';
import { cn } from '../lib/cn';
import { maskCnpj } from '../lib/forms';
import { limits } from '../lib/limits';
import { useModalDialog } from '../lib/useModalDialog';
import { bracketText, metal, priceOf, priceText, type PlanName } from '../plans';
import { makeQuote, noClient, validDays, type Client } from './quote';
import { QuoteOutcome } from './QuoteOutcome';
import { ResellerInvite } from './ResellerInvite';
import { useQuoteBuyer, type Errors } from './useQuoteBuyer';
import { pdf, useQuoteSending } from './useQuoteSending';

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
  const boleto = useBoleto();
  const id = useId();
  const buyer = useQuoteBuyer(client);
  const sending = useQuoteSending(from);
  const { data, errors, lookup } = buyer;
  const { busy } = sending;

  const ref = useModalDialog(open, () => {
    buyer.reopen();
    sending.forget();
    // the PDF's code starts loading now: on a phone the share sheet wants the click to be recent when the PDF is ready
    pdf().then(module => module.preload()).catch(() => undefined);
  });

  const change = (key: keyof Client, value: string) => {
    buyer.change(key, value);
    sending.forget();
  };

  const run = async (how: 'pdf' | 'mail') => {
    if (busy) return;
    const first = buyer.wrong();
    if (first) {
      document.getElementById(`${id}-${first}`)?.focus();
      return;
    }
    const quote = makeQuote(plan, people, data, boleto);
    if (quote) await sending.run(how, quote);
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
        <QuoteOutcome result={sending.result} whyUnsent={sending.whyUnsent} sentTo={sending.sentTo} onDownloadHeld={sending.downloadHeld} />
        <p className="-mt-2 text-[13px] leading-relaxed text-muted">Seu nome e e-mail vão no orçamento e chegam à SIPAT Online, só para respondermos ao seu pedido.</p>
        {onPartner && <ResellerInvite onClick={onPartner} />}
        <button type="button" onClick={onClose} aria-label="Fechar"
          className="absolute top-5 right-5 grid size-10 place-items-center rounded-full text-muted transition-[background-color,color,scale] duration-150 hover:bg-canvas hover:text-ink active:scale-[0.94] focus-visible:outline-2 focus-visible:outline-brand">
          <X aria-hidden="true" className="size-5" />
        </button>
      </form>
    </dialog>
  );
}
