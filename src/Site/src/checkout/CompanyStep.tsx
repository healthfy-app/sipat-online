import { ArrowRight, Info } from 'lucide-react';
import type { FormEvent, RefObject } from 'react';
import { button, field, stepTitle } from '../components/ui';
import { portalDomain } from '../lib/address';
import { cn } from '../lib/cn';
import { CompanyRecord } from './CompanyRecord';
import { Field } from './Field';
import { RenewalCompany } from './RenewalCheckout';
import { describedBy, type CheckoutDetails } from './useCheckoutDetails';
import { limits } from '../lib/limits';

const knownNotice = "Essa empresa já é cliente da SIPAT Online. Para fazer outra SIPAT no mesmo endereço, use 'Fazer outra SIPAT' no painel da empresa.";

/** The first step: the company, by its CNPJ, with its name and the address of its portal. */
export function CompanyStep({ details, partner, onSubmit, heading, className }: {
  details: CheckoutDetails;
  /** A partner buying for its customer. */
  partner: boolean;
  onSubmit: (event: FormEvent) => void; heading: RefObject<HTMLHeadingElement | null>; className: string;
}) {
  const { errors, cnpj, company, address, lookup, fixed, known } = details;
  return (
    <form onSubmit={onSubmit} noValidate className={cn('flex flex-col gap-5', className)}>
      <div>
        <h1 ref={heading} tabIndex={-1} className={stepTitle}>{fixed ? 'Outra SIPAT da sua empresa' : partner ? 'Empresa do seu cliente' : 'Sua empresa'}</h1>
        <p className="mt-1.5 text-base text-muted">{fixed ? 'A empresa e o endereço do portal continuam os mesmos. Confira o CNPJ de quem compra.' : 'Com o CNPJ a gente preenche o resto.'}</p>
      </div>
      <Field id="campo-cnpj" label="CNPJ" error={errors.cnpj}>
        <input id="campo-cnpj" value={cnpj} onChange={event => details.changeCnpj(event.target.value)} placeholder="00.000.000/0000-00"
          autoComplete="off" autoCapitalize="characters" spellCheck={false} aria-invalid={!!errors.cnpj} aria-describedby={describedBy(errors, 'cnpj')} className={field} />
        <CompanyRecord lookup={lookup} />
        {known && (
          <p role="status" className="mt-2 flex items-start gap-2 text-sm leading-relaxed font-semibold text-muted">
            <Info aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-brand" />{knownNotice}
          </p>
        )}
      </Field>
      {fixed ? (
        <RenewalCompany renewal={fixed} />
      ) : <>
        <Field id="campo-company" label="Nome da empresa, como as pessoas vão ver" error={errors.company}>
          <input id="campo-company" value={company} onChange={event => details.changeCompany(event.target.value)}
            autoComplete="organization" maxLength={limits.companyName} aria-invalid={!!errors.company} aria-describedby={describedBy(errors, 'company')} className={field} />
        </Field>
        <Field id="campo-key" label="Endereço do portal da empresa" error={errors.key} hint="É o link que as pessoas da empresa vão usar para entrar.">
          <div className={cn('flex h-13 items-center overflow-hidden rounded-[14px] border-[1.5px] bg-surface transition-[border-color,box-shadow] duration-150 focus-within:ring-4',
            errors.key ? 'border-danger focus-within:ring-danger/15' : 'border-line-strong focus-within:border-brand focus-within:ring-brand/15')}>
            <input id="campo-key" value={address} onChange={event => details.changeKey(event.target.value)}
              autoComplete="off" autoCapitalize="none" spellCheck={false} placeholder="suaempresa" aria-invalid={!!errors.key} aria-describedby={describedBy(errors, 'key', true)}
              className="h-full min-w-0 flex-1 bg-transparent pr-1 pl-3.5 text-right text-base font-bold text-brand outline-none placeholder:font-semibold placeholder:text-muted/60" />
            <span className="pr-3.5 pl-0.5 font-semibold text-muted">.{portalDomain()}</span>
          </div>
        </Field>
      </>}
      <button type="submit" className={button('signal', 'md', 'self-start')}>Continuar <ArrowRight aria-hidden="true" className="size-[18px]" /></button>
    </form>
  );
}
