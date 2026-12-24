import { LoaderCircle, ShieldCheck, X } from 'lucide-react';
import { useEffect, useId, useRef } from 'react';
import { CompanyRecord } from '../checkout/CompanyRecord';
import { Field } from '../checkout/Field';
import { button, field } from '../components/ui';
import { cn } from '../lib/cn';
import { portalDomain } from '../lib/address';
import { maskCnpj, maskPhone } from '../lib/forms';
import { limits } from '../lib/limits';
import { useModalDialog } from '../lib/useModalDialog';
import { PartnerSent } from './PartnerSent';
import { usePartnerApplication, type Key } from './usePartnerApplication';

/**
 * "Quero ser parceiro": the reseller's company, the address of its portal and who will manage it, with the password
 * that person will use. Nothing is paid. The platform makes the portal at once and keeps it closed: SIPAT Online approves
 * each partner, and the dialog says so before the form and again once the request is sent.
 */
export function PartnerDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const id = useId();
  const application = usePartnerApplication(id);
  const { data, address, lookup, errors, busy, failure, sent, change, send } = application;
  const title = useRef<HTMLHeadingElement>(null);
  // the form that had the focus is gone: the confirmation's title takes it, and is read aloud
  useEffect(() => { if (sent) title.current?.focus(); }, [sent]);
  const ref = useModalDialog(open, application.reopen);

  const described = (key: Key) => (errors[key] ? `${id}-${key}-erro` : undefined);
  const input = (key: Key) => ({
    id: `${id}-${key}`, 'aria-invalid': !!errors[key], 'aria-describedby': described(key), className: field,
  });

  return (
    <dialog ref={ref} aria-labelledby={`${id}-title`} onClose={onClose} onClick={event => { if (event.target === event.currentTarget) onClose(); }}
      className="m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-[600px] overflow-y-auto rounded-[28px] bg-surface p-0 text-ink shadow-[0_40px_100px_-30px_--alpha(var(--color-forest-950)/60%)] backdrop:bg-forest-950/60 backdrop:backdrop-blur-[2px] open:motion-safe:animate-dialog motion-safe:backdrop:animate-backdrop">
      <div className="relative">
        <div className="relative isolate overflow-clip bg-forest-900 px-6 pt-8 pb-7 text-white sm:px-8">
          <div aria-hidden="true" className="pointer-events-none absolute -top-24 -right-16 -z-10 size-72 rounded-full bg-[radial-gradient(closest-side,--alpha(var(--color-signal)/22%),transparent)]" />
          <p className="text-[13px] font-extrabold uppercase tracking-[0.08em] text-signal">Parceiro revendedor</p>
          <h2 ref={title} id={`${id}-title`} tabIndex={-1} className="mt-2 pr-10 outline-none font-display text-[28px] font-extrabold leading-tight tracking-[-0.02em]">
            {sent ? 'Pedido enviado' : 'Revenda a SIPAT Online'}
          </h2>
          <p className="mt-2 max-w-[440px] text-[15px] leading-relaxed text-moss-125">
            {sent ? 'Agora é com a gente.' : 'Sem custo para se cadastrar. Você ganha um portal com a sua marca, a tabela de revenda e uma empresa de demonstração.'}
          </p>
        </div>

        {sent ? <PartnerSent sent={sent} onClose={onClose} /> : (
          <form onSubmit={event => void send(event)} noValidate className="flex flex-col gap-5 p-6 sm:p-8">
            <p className="flex items-start gap-3 rounded-[18px] bg-signal-soft p-4 text-sm leading-relaxed text-signal-ink">
              <ShieldCheck aria-hidden="true" className="mt-0.5 size-5 shrink-0" />
              <span><strong>Todo parceiro passa pela aprovação da SIPAT Online.</strong> O portal é criado agora e abre quando o pedido for aprovado; você é avisado por e-mail.</span>
            </p>
            <fieldset className="flex flex-col gap-4">
              <legend className="mb-4 text-[15px] font-extrabold">Sua empresa</legend>
              <Field id={`${id}-cnpj`} label="CNPJ" error={errors.cnpj}>
                <input {...input('cnpj')} value={data.cnpj} onChange={event => change('cnpj', maskCnpj(event.target.value))} placeholder="00.000.000/0000-00"
                  autoComplete="off" autoCapitalize="characters" spellCheck={false} required />
                <CompanyRecord lookup={lookup} />
              </Field>
              <Field id={`${id}-name`} label="Nome da empresa" error={errors.name} hint="É o nome que aparece no seu portal de parceiro.">
                <input {...input('name')} value={data.name} onChange={event => change('name', event.target.value)} autoComplete="organization" maxLength={limits.companyName} required />
              </Field>
              <Field id={`${id}-key`} label="Endereço do seu portal" error={errors.key}>
                <div className={cn('flex h-13 items-center rounded-[14px] border-[1.5px] bg-surface pr-3.5 transition-[border-color,box-shadow] duration-150 focus-within:ring-4',
                  errors.key ? 'border-danger focus-within:ring-danger/15' : 'border-line-strong focus-within:border-brand focus-within:ring-brand/15')}>
                  <input id={`${id}-key`} value={address} onChange={event => change('key', event.target.value.toLowerCase().replace(/\s/g, '-'))}
                    autoComplete="off" autoCapitalize="none" spellCheck={false} placeholder="suaempresa" aria-invalid={!!errors.key} aria-describedby={described('key')}
                    className="h-full min-w-0 flex-1 rounded-[14px] bg-transparent pl-3.5 text-base font-semibold text-ink outline-none placeholder:font-medium placeholder:text-muted/70" />
                  <span className="shrink-0 text-[15px] font-semibold text-muted">.{portalDomain()}</span>
                </div>
              </Field>
            </fieldset>
            <fieldset className="flex flex-col gap-4">
              <legend className="mb-4 text-[15px] font-extrabold">Quem vai cuidar do portal</legend>
              <div className="grid gap-4 sm:grid-cols-2">
                <Field id={`${id}-managerName`} label="Seu nome" error={errors.managerName}>
                  <input {...input('managerName')} value={data.managerName} onChange={event => change('managerName', event.target.value)} autoComplete="name" maxLength={limits.name} required />
                </Field>
                <Field id={`${id}-phone`} label="Celular" error={errors.phone}>
                  <input {...input('phone')} type="tel" inputMode="tel" value={data.phone} onChange={event => change('phone', maskPhone(event.target.value))} autoComplete="tel-national" placeholder="(00) 00000-0000" required />
                </Field>
              </div>
              <Field id={`${id}-email`} label="E-mail" error={errors.email} hint="É com ele que você entra no portal.">
                <input {...input('email')} type="email" value={data.email} onChange={event => change('email', event.target.value)} autoComplete="email" spellCheck={false} maxLength={limits.email} required />
              </Field>
              <Field id={`${id}-password`} label="Crie uma senha" error={errors.password} hint={`Pelo menos ${limits.shortestPassword} caracteres.`}>
                <input {...input('password')} type="password" value={data.password} onChange={event => change('password', event.target.value)} autoComplete="new-password" maxLength={limits.longestPassword} required />
              </Field>
            </fieldset>
            {failure && <p role="alert" className="text-sm font-semibold text-danger">{failure}</p>}
            <button type="submit" disabled={busy} className={button('signal', 'md')}>
              {busy && <LoaderCircle aria-hidden="true" className="size-[18px] motion-safe:animate-spin" />}Enviar pedido de parceria
            </button>
            <p className="-mt-2 text-[13px] leading-relaxed text-muted">Seus dados chegam só à SIPAT Online, para analisar o pedido e falar com você.</p>
          </form>
        )}
        <button type="button" onClick={onClose} aria-label="Fechar"
          className="absolute top-5 right-5 grid size-10 place-items-center rounded-full text-white/80 transition-[background-color,color,scale] duration-150 hover:bg-white/10 hover:text-white active:scale-[0.94] focus-visible:outline-2 focus-visible:outline-signal">
          <X aria-hidden="true" className="size-5" />
        </button>
      </div>
    </dialog>
  );
}
