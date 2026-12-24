import { Check, FileDown } from 'lucide-react';
import { useState } from 'react';
import { button, field } from '../components/ui';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { digitsOf } from '../lib/forms';
import { bracketText, largest, metal, peopleFrom, planNames, priceOf, priceText, type PlanName } from '../plans';
import { QuoteDialog } from '../quote/QuoteDialog';
import type { Client } from '../quote/quote';
import { inWords, type Way } from './ways';

/**
 * "Seu pedido": the plan and the number of people, which can change until the order is placed, and the quote in PDF with the
 * company the buyer has typed so far. A placed order has its own page (OrderPage).
 */
export function OrderSummary({ plan, onPlan, people, onPeople, locked, resale = false, ways, slow, client }: {
  plan: PlanName; onPlan: (plan: PlanName) => void; people: string; onPeople: (value: string) => void; locked: boolean;
  /** A purchase at the partner's table, new or a renewal: no quote here, which would show the partner's cost to its customer. */
  resale?: boolean;
  /** The ways the purchase can be paid, and whether the one chosen takes days to be confirmed: then the portal opens before it. */
  ways: Way[]; slow: boolean; client: Client;
}) {
  const count = peopleFrom(people);
  const price = priceOf(plan, count);
  const [quoting, setQuoting] = useState(false);
  return (
    <aside aria-labelledby="pedido-titulo" className="flex flex-col gap-5 rounded-[28px] bg-surface p-6 sm:p-7 lg:sticky lg:top-6">
      <h2 id="pedido-titulo" className="text-xl font-extrabold">Seu pedido</h2>
      <div role="radiogroup" aria-label="Plano" className="grid grid-cols-2 gap-2">
        {planNames.map(name => (
          <label key={name}
            className={cn('relative grid h-12 cursor-pointer place-items-center rounded-[14px] text-[15px] font-extrabold transition-[scale,box-shadow,background-color] duration-200 active:scale-[0.97] has-disabled:cursor-not-allowed has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-brand',
              name === plan ? cn(metal[name], 'shadow-[0_8px_18px_-10px_--alpha(var(--color-forest-900)/60%)]') : 'bg-surface text-ink inset-ring inset-ring-line-strong hover:bg-canvas has-disabled:opacity-50')}>
            <input type="radio" name="plano-do-pedido" checked={name === plan} disabled={locked} onChange={() => onPlan(name)} className="sr-only" />
            {name}
          </label>
        ))}
      </div>
      <div className="flex flex-col gap-2">
        <label htmlFor="pedido-pessoas" className="text-sm font-bold">Pessoas</label>
        <input id="pedido-pessoas" type="text" inputMode="numeric" autoComplete="off" value={people} disabled={locked} onChange={event => onPeople(digitsOf(event.target.value))}
          className={cn(field, 'disabled:bg-canvas disabled:text-muted')} />
        <p className="text-[13px] text-muted" aria-live="polite">
          {price.kind === 'proposal'
            ? <>Mais de {largest} pessoas: <a href={whatsapp(`Oi, somos mais de ${largest} pessoas e queremos uma proposta da SIPAT Online.`)} target="_blank" rel="noopener noreferrer" className="font-bold text-brand underline underline-offset-4">fale com a gente</a>.</>
            : <>Faixa: {bracketText(count)}</>}
        </p>
      </div>
      <dl className="flex flex-col gap-2.5 border-t border-hairline pt-4 text-[15px]">
        <div className="flex justify-between gap-3"><dt className="text-muted">Plano {plan}</dt><dd className="font-bold">{priceText(price)}</dd></div>
        <div className="flex justify-between gap-3"><dt className="text-muted">Acesso</dt><dd className="text-right font-bold">{slow ? 'assim que a nossa equipe liberar' : 'assim que o pagamento cair'}</dd></div>
        <div className="flex justify-between gap-3"><dt className="text-muted">Validade</dt><dd className="font-bold">uma SIPAT, 30 dias de acesso</dd></div>
        <div className="mt-1 flex items-baseline justify-between gap-3 border-t border-hairline pt-3.5">
          <dt className="text-[17px] font-extrabold">Total</dt>
          <dd key={`${plan}-${priceText(price)}`} className="font-display text-3xl font-extrabold tracking-[-0.02em] motion-safe:animate-caption">{priceText(price)}</dd>
        </div>
      </dl>
      <ul className="flex flex-col gap-2.5 text-sm text-ink-soft">
        {[`Pagamento por ${inWords(ways) || 'Pix'}`, slow ? 'Sem reunião e sem esperar o banco' : 'Sem reunião e sem esperar', 'Certificado e relatório por dia em todos os planos'].map(item => (
          <li key={item} className="flex items-start gap-2"><Check aria-hidden="true" className="mt-px size-[18px] shrink-0 text-brand" />{item}</li>
        ))}
      </ul>
      {price.kind === 'value' && !resale && (
        <div className="flex flex-col gap-2.5 border-t border-hairline pt-4">
          <p className="text-sm font-semibold text-ink-soft">A compra passa por aprovação?</p>
          <button type="button" onClick={() => setQuoting(true)} className={button('outline', 'sm', 'w-full')}>
            <FileDown aria-hidden="true" className="size-[18px]" />Orçamento em PDF
          </button>
        </div>
      )}
      <QuoteDialog open={quoting} onClose={() => setQuoting(false)} plan={plan} people={count} client={client} from="compra" />
    </aside>
  );
}
