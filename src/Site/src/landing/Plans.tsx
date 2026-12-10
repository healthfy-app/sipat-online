import { Link } from 'react-router-dom';
import { button, container, numberField } from '../components/ui';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { Reveal } from '../lib/motion';
import { bracketOf, bracketText, largest, metal, peopleFrom, plans, priceOf, priceText, shortcuts, type Plan, type PlanName } from '../plans';
import { Heading } from './parts';

/** The four plans with the price of the bracket typed above them; the quiz below can point at one. */
export function Plans({ people, onPeople, recommended }: { people: string; onPeople: (value: string) => void; recommended: PlanName | null }) {
  const count = peopleFrom(people);
  return (
    <section id="planos" className="bg-canvas py-24 lg:py-32">
      <div className={container}>
        <Heading eyebrow="Planos" parts={[{ text: 'Preço na página, sem pedir orçamento.' }]} />
        <div className="mt-8 flex flex-wrap items-center gap-3">
          <label htmlFor="pessoas-planos" className="text-base font-bold">Quantas pessoas?</label>
          <input id="pessoas-planos" type="number" inputMode="numeric" min={1} value={people} onChange={event => onPeople(event.target.value)}
            className={cn('h-11 w-32 rounded-[10px] border border-line-strong bg-surface px-3.5 text-lg font-semibold text-ink tabular-nums outline-none transition-[border-color,box-shadow] duration-150 focus:border-brand focus:ring-4 focus:ring-brand/15', numberField)} />
          <div role="group" aria-label="Faixas de pessoas" className="flex flex-wrap gap-1.5">
            {shortcuts.map(top => (
              <button key={top} type="button" aria-pressed={count === top} onClick={() => onPeople(String(top))}
                className="h-11 rounded-lg border border-line bg-surface px-3.5 text-[15px] font-semibold text-ink tabular-nums transition-[background-color,border-color,color,scale] duration-150 hover:border-line-strong active:scale-[0.97] aria-pressed:border-forest-900 aria-pressed:bg-forest-900 aria-pressed:text-white dark:aria-pressed:border-mint-300 dark:aria-pressed:bg-mint-300 dark:aria-pressed:text-forest-950 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand">
                {top.toLocaleString('pt-BR')}
              </button>
            ))}
          </div>
          <span className="text-[15px] text-muted" aria-live="polite">Faixa: <strong className="font-semibold text-ink">{bracketText(count)}</strong></span>
        </div>
        <div className="mt-10 grid items-stretch gap-4 sm:grid-cols-2 xl:grid-cols-4">
          {plans.map((plan, index) => (
            <Reveal key={plan.name} delay={index * 60} className="h-full">
              <PlanCard plan={plan} people={count} highlight={plan.name === (recommended ?? 'Diamante') ? (recommended ? 'Indicado para vocês' : 'O mais completo') : null} />
            </Reveal>
          ))}
        </div>
        <p className="mt-6 text-sm text-muted">
          Mais de {largest} pessoas? <a href={whatsapp(`Oi, somos mais de ${largest} pessoas e queremos uma proposta da SIPAT Online.`)} target="_blank" rel="noopener noreferrer" className="font-bold text-brand underline underline-offset-4 hover:text-ink">Fale com a gente</a> e montamos a proposta da sua empresa.
        </p>
      </div>
    </section>
  );
}

/**
 * One plan. Until the quiz points at one, the most complete plan stands out, so the eye knows where to start: a still
 * dark outline and a label on its edge, no moving border.
 */
function PlanCard({ plan, people, highlight }: { plan: Plan; people: number; highlight: string | null }) {
  const recommended = highlight !== null;
  const price = priceOf(plan.name, people);
  const top = bracketOf(people);
  return (
    <div className={cn('relative flex h-full flex-col gap-4 rounded-2xl bg-surface p-6', recommended ? 'inset-ring-2 inset-ring-forest-900 dark:inset-ring-mint-300' : 'inset-ring inset-ring-line')}>
      {highlight && <span className="absolute -top-3 left-6 rounded-md bg-forest-900 px-2.5 py-1 text-xs font-bold text-white dark:bg-mint-300 dark:text-forest-950">{highlight}</span>}
      <span className="flex items-center gap-2 text-sm font-bold"><span aria-hidden="true" className={cn('size-3 rounded-[4px]', metal[plan.name])} />{plan.name}</span>
      <p className="min-h-12 text-base font-semibold leading-snug">{plan.pitch}</p>
      <div>
        <p key={`${plan.name}-${top ?? 'acima'}`} className="font-display text-[36px] font-bold leading-none tracking-[-0.03em] tabular-nums motion-safe:animate-caption">{priceText(price)}</p>
        <p className="mt-2 text-sm text-muted">{top ? `para até ${top.toLocaleString('pt-BR')} pessoas, por SIPAT, com 30 dias de acesso` : `acima de ${largest} pessoas`}</p>
      </div>
      <Link to={`/contratar?plano=${plan.name}&pessoas=${people}`} className={button(recommended ? 'signal' : 'dark', 'md', 'w-full')}>{plan.cta}</Link>
      <div className="flex flex-1 flex-col gap-3 border-t border-hairline pt-5">
        <p className="text-[13px] font-semibold text-ink-soft">{plan.head}</p>
        <ul className="flex flex-col gap-2.5">
          {plan.features.map(feature => (
            <li key={feature.text} className="flex items-start gap-2.5 text-sm font-medium leading-snug">
              <feature.icon aria-hidden="true" className="mt-px size-[18px] shrink-0 text-brand" />{feature.text}
            </li>
          ))}
        </ul>
      </div>
    </div>
  );
}
