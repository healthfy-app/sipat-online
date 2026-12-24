import { FileDown, Handshake } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { button, container } from '../components/ui';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { digitsOf } from '../lib/forms';
import { Reveal } from '../lib/motion';
import { bracketOf, bracketText, largest, metal, peopleFrom, plans, priceOf, priceText, shortcuts, topPlan, type Plan, type PlanName } from '../plans';
import { QuoteDialog } from '../quote/QuoteDialog';
import { Heading } from './parts';

/**
 * The four plans with the price of the bracket typed above them; the quiz below can point at one. Each plan gives its
 * quote in PDF, for the companies that buy only after a committee approves.
 */
export function Plans({ people, onPeople, recommended, onPartner }: {
  people: string; onPeople: (value: string) => void; recommended: PlanName | null; onPartner?: () => void;
}) {
  const count = peopleFrom(people);
  // the plan stays while the dialog closes, so its content does not change on the way out
  const [quote, setQuote] = useState<{ plan: PlanName; open: boolean }>({ plan: plans[0].name, open: false });
  return (
    <section id="planos" className="bg-canvas py-16 lg:py-20">
      <div className={container}>
        <div className="flex flex-wrap items-end justify-between gap-x-10 gap-y-6">
          <Heading eyebrow="Planos" parts={[{ text: 'Escolha seu plano. ' }, { text: 'Orçamento na tela.', accent: true }]} />
          {onPartner && (
            <Reveal delay={120} className="flex flex-col gap-2.5 max-sm:w-full">
              <p className="text-[15px] font-semibold text-muted">Vende SIPAT para outras empresas?</p>
              <button type="button" onClick={onPartner} className={button('outline', 'md', 'w-full')}>
                <Handshake aria-hidden="true" className="size-5" />Quero ser parceiro
              </button>
            </Reveal>
          )}
        </div>
        <Reveal delay={120} className="mt-8 flex flex-wrap items-center gap-3">
          <label htmlFor="pessoas-planos" className="text-base font-extrabold">Quantas pessoas?</label>
          <input id="pessoas-planos" type="text" inputMode="numeric" autoComplete="off" value={people} onChange={event => onPeople(digitsOf(event.target.value))}
            className={cn('h-12 w-36 min-w-0 rounded-[14px] border-[1.5px] border-line-strong bg-surface px-3.5 text-lg font-bold text-ink outline-none transition-[border-color,box-shadow] duration-150 focus:border-brand focus:ring-4 focus:ring-brand/15')} />
          <div role="group" aria-label="Faixas de pessoas" className="flex flex-wrap gap-2">
            {shortcuts.map(top => (
              <button key={top} type="button" aria-pressed={count === top} onClick={() => onPeople(String(top))}
                className="h-12 rounded-full border-[1.5px] border-ink bg-surface px-4.5 text-[15px] font-bold text-ink transition-[background-color,color,scale] duration-150 hover:bg-mint-50 active:scale-[0.96] aria-pressed:bg-forest-900 aria-pressed:text-white dark:aria-pressed:bg-mint-300 dark:aria-pressed:text-forest-950 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand">
                {top.toLocaleString('pt-BR')}
              </button>
            ))}
          </div>
          <span className="text-[15px] font-semibold text-muted" aria-live="polite">Faixa: {bracketText(count)}</span>
        </Reveal>
        <div className="mt-10 grid items-stretch gap-4 sm:grid-cols-2 xl:grid-cols-4">
          {plans.map((plan, index) => (
            <Reveal key={plan.name} delay={index * 90} className="h-full">
              <PlanCard plan={plan} people={count} highlight={plan.name === (recommended ?? topPlan) ? (recommended ? 'Indicado para vocês' : 'O mais completo') : null}
                onQuote={() => setQuote({ plan: plan.name, open: true })} />
            </Reveal>
          ))}
        </div>
        <p className="mt-6 text-sm text-muted">
          Mais de {largest} pessoas? <a href={whatsapp(`Oi, somos mais de ${largest} pessoas e queremos uma proposta da SIPAT Online.`)} target="_blank" rel="noopener noreferrer" className="font-bold text-brand underline underline-offset-4 hover:text-ink">Fale com a gente</a> e montamos a proposta da sua empresa.
        </p>
      </div>
      <QuoteDialog open={quote.open} onClose={() => setQuote(current => ({ ...current, open: false }))} plan={quote.plan} people={count} from="planos"
        onPartner={onPartner && (() => { setQuote(current => ({ ...current, open: false })); onPartner(); })} />
    </section>
  );
}

/** One plan. Until the quiz points at one, the most complete plan stands out, so the eye knows where to start. */
function PlanCard({ plan, people, highlight, onQuote }: { plan: Plan; people: number; highlight: string | null; onQuote: () => void }) {
  const recommended = highlight !== null;
  // the page's own table, always: on the way back from a partner's purchase that one is still in place for a moment
  const price = priceOf(plan.name, people, 'cliente');
  const top = bracketOf(people);
  const card = (
    <div className="flex h-full flex-col gap-4 rounded-[26px] bg-surface p-6">
      <span className={cn('self-start rounded-full px-3.5 py-1.5 text-sm font-extrabold', metal[plan.name])}>{plan.name}</span>
      <p className="min-h-12 text-base font-semibold leading-snug">{plan.pitch}</p>
      <div>
        <p key={`${plan.name}-${top ?? 'acima'}`} className="font-display text-[40px] font-extrabold leading-none tracking-[-0.02em] motion-safe:animate-caption">{priceText(price)}</p>
        <p className="mt-1.5 text-sm text-muted">{top ? `para até ${top.toLocaleString('pt-BR')} pessoas, por SIPAT, com 30 dias de acesso` : `acima de ${largest} pessoas`}</p>
      </div>
      <div className="flex flex-col gap-1.5">
        <Link to={`/contratar?plano=${plan.name}&pessoas=${people}`} className={button(recommended ? 'signal' : 'dark', 'md', 'w-full')}>{plan.cta}</Link>
        {price.kind === 'value' && (
          <button type="button" onClick={onQuote}
            className="inline-flex h-11 items-center justify-center gap-2 rounded-2xl text-[15px] font-bold text-brand underline-offset-4 transition-[background-color,scale] duration-150 hover:bg-mint-50 hover:underline active:scale-[0.97] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand">
            <FileDown aria-hidden="true" className="size-[18px]" />Orçamento em PDF
          </button>
        )}
      </div>
      <div className="flex flex-1 flex-col gap-2.5 rounded-[18px] bg-mint-50 p-4">
        <p className="text-[13px] font-extrabold text-brand">{plan.head}</p>
        <ul className="flex flex-col gap-2.5">
          {plan.features.map(feature => (
            <li key={feature.text} className="flex items-start gap-2.5 text-sm font-semibold leading-snug">
              <feature.icon aria-hidden="true" className="mt-px size-[18px] shrink-0 text-brand" />{feature.text}
            </li>
          ))}
        </ul>
      </div>
    </div>
  );
  if (!recommended) return <div className="h-full rounded-[28px] bg-surface p-[2px] inset-ring inset-ring-line">{card}</div>;
  return (
    <div className="relative h-full">
      <span className="absolute -top-3.5 right-5 z-10 rounded-full bg-signal px-3 py-1.5 text-xs font-extrabold text-forest-900 shadow-[0_8px_20px_-8px_--alpha(var(--color-signal-deep)/80%)] motion-safe:animate-pop">{highlight}</span>
      <div className="relative isolate h-full overflow-clip rounded-[28px] p-[2px]">
        <span aria-hidden="true" className="absolute top-1/2 left-1/2 -z-10 aspect-square w-[320%] -translate-x-1/2 -translate-y-1/2 bg-[conic-gradient(from_0deg,var(--color-signal),var(--color-signal-deep)_18%,var(--color-signal-soft)_34%,var(--color-signal)_50%,var(--color-signal-deep)_68%,var(--color-signal-soft)_84%,var(--color-signal))] motion-safe:animate-turn" />
        {card}
      </div>
    </div>
  );
}
