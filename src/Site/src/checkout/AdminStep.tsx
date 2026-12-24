import { ArrowLeft, ArrowRight } from 'lucide-react';
import type { FormEvent, RefObject } from 'react';
import { button, errorText, field, stepTitle } from '../components/ui';
import { privacyPage } from '../lib/company';
import { cn } from '../lib/cn';
import { maskPhone } from '../lib/forms';
import { Field } from './Field';
import { describedBy, type CheckoutDetails } from './useCheckoutDetails';
import { limits } from '../lib/limits';

/** The second step: who will manage the company on the platform. */
export function AdminStep({ details, onSubmit, onBack, heading, className }: {
  details: CheckoutDetails; onSubmit: (event: FormEvent) => void; onBack: () => void; heading: RefObject<HTMLHeadingElement | null>; className: string;
}) {
  const { errors, name, email, phone, terms, fixed } = details;
  return (
    <form onSubmit={onSubmit} noValidate className={cn('flex flex-col gap-5', className)}>
      <div>
        <h1 ref={heading} tabIndex={-1} className={stepTitle}>Quem vai administrar</h1>
        <p className="mt-1.5 text-base text-muted">{fixed ? 'Esta pessoa recebe o recibo. Quem já administra a empresa continua entrando com a conta de sempre.' : 'Esta pessoa entra com o e-mail e cria a senha no fim da compra.'}</p>
      </div>
      <Field id="campo-name" label="Nome completo" error={errors.name}>
        <input id="campo-name" value={name} onChange={event => details.changeName(event.target.value)} autoComplete="name" maxLength={limits.name}
          aria-invalid={!!errors.name} aria-describedby={describedBy(errors, 'name')} className={field} />
      </Field>
      <div className="grid gap-5 sm:grid-cols-[minmax(0,1.3fr)_minmax(0,1fr)]">
        <Field id="campo-email" label="E-mail de trabalho" error={errors.email}>
          <input id="campo-email" type="email" value={email} onChange={event => details.changeEmail(event.target.value)} autoComplete="email" spellCheck={false} maxLength={limits.email}
            aria-invalid={!!errors.email} aria-describedby={describedBy(errors, 'email')} className={field} />
        </Field>
        <Field id="campo-phone" label="Celular (WhatsApp)" error={errors.phone}>
          <input id="campo-phone" type="tel" inputMode="tel" value={phone} onChange={event => details.changePhone(maskPhone(event.target.value))} autoComplete="tel-national"
            placeholder="(31) 99999-0000" aria-invalid={!!errors.phone} aria-describedby={describedBy(errors, 'phone')} className={field} />
        </Field>
      </div>
      <div className="flex flex-col gap-2">
        <label className="flex cursor-pointer items-start gap-3 text-[15px] leading-normal">
          <input id="campo-terms" type="checkbox" checked={terms} onChange={event => details.changeTerms(event.target.checked)}
            aria-invalid={!!errors.terms} aria-describedby={describedBy(errors, 'terms')} className="mt-0.5 size-5 shrink-0 accent-brand" />
          <span>Li e aceito a <a href={privacyPage} target="_blank" rel="noopener noreferrer" className="font-bold text-brand underline underline-offset-4">política de privacidade</a> e os termos de uso da SIPAT Online.</span>
        </label>
        {errors.terms && <p id="campo-terms-erro" className={errorText}>{errors.terms}</p>}
      </div>
      <div className="flex flex-wrap gap-3">
        <button type="button" onClick={onBack} className={button('outline')}><ArrowLeft aria-hidden="true" className="size-[18px]" />Voltar</button>
        <button type="submit" className={button('signal')}>Continuar <ArrowRight aria-hidden="true" className="size-[18px]" /></button>
      </div>
    </form>
  );
}
