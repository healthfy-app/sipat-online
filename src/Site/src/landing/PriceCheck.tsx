import { ArrowRight, Check } from 'lucide-react';
import type { FormEvent } from 'react';
import { button, numberField } from '../components/ui';
import { cn } from '../lib/cn';
import { mark } from '../lib/funnel';
import { scrollToPart } from '../lib/motion';
import { largest, peopleFrom, rangeText, shortcuts } from '../plans';

/**
 * The price question of the top of the page: how many people, the bracket that number falls in, and the way to the plans
 * with it. The number is the page's own (the plans read the same one), so what is typed here is what the plans price.
 */
export function PriceCheck({ people, onPeople }: { people: string; onPeople: (value: string) => void }) {
  const count = peopleFrom(people);
  const range = rangeText(count);
  const showPlans = (event: FormEvent) => { event.preventDefault(); mark('viu_o_preco', { pessoas: count }); scrollToPart('planos'); };
  return (
    <form onSubmit={showPlans} aria-labelledby="preco-titulo"
      className="w-full min-w-0 rounded-2xl bg-surface p-6 text-ink shadow-[0_28px_60px_-32px_rgba(0,0,0,0.6)] sm:p-8 dark:ring-1 dark:ring-white/10">
      <p id="preco-titulo" className="text-[13px] font-bold uppercase tracking-[0.08em] text-muted">Preço por SIPAT</p>
      <label htmlFor="pessoas-topo" className="mt-2 block font-display text-[22px] font-bold leading-snug tracking-[-0.01em]">
        Quantas pessoas vão participar?
      </label>
      <div className="mt-5 flex h-16 items-center gap-3 rounded-xl border-[1.5px] border-line-strong bg-surface pr-4 transition-[border-color,box-shadow] duration-150 focus-within:border-brand focus-within:ring-4 focus-within:ring-brand/15">
        <input id="pessoas-topo" type="number" inputMode="numeric" min={1} value={people} onChange={event => onPeople(event.target.value)}
          aria-describedby="pessoas-faixa"
          className={cn('h-full min-w-0 flex-1 rounded-xl bg-transparent pl-4 font-display text-[28px] font-bold tabular-nums text-ink outline-none', numberField)} />
        <span className="text-base font-semibold text-muted">pessoas</span>
      </div>
      <div role="group" aria-label="Quantidades comuns" className="mt-3 grid grid-cols-3 gap-1.5 sm:grid-cols-6">
        {shortcuts.map(value => {
          const chosen = people.trim() !== '' && count === value;
          return (
            <button key={value} type="button" aria-pressed={chosen} onClick={() => onPeople(String(value))}
              className={cn('h-11 cursor-pointer rounded-lg sm:h-9 text-[13px] font-semibold tabular-nums transition-[background-color,color,scale] duration-150 ease-out active:scale-[0.96] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand',
                chosen ? 'bg-forest-900 text-white dark:bg-mint-300 dark:text-forest-950' : 'bg-canvas text-ink-soft hover:bg-mint-100 hover:text-ink')}>
              {value.toLocaleString('pt-BR')}
            </button>
          );
        })}
      </div>
      <p id="pessoas-faixa" aria-live="polite" className="mt-6 flex items-start gap-2.5 text-[15px] font-semibold leading-snug">
        <Check aria-hidden="true" className="mt-px size-[18px] shrink-0 text-brand" />
        {range ? <span>Faixa de preço {range}</span> : <span>Mais de {largest} pessoas: o preço vem numa proposta</span>}
      </p>
      <button type="submit" className={button('dark', 'md', 'mt-5 w-full')}>
        Ver o preço <ArrowRight aria-hidden="true" className="size-[18px]" />
      </button>
      <p className="mt-4 text-[13px] leading-relaxed text-muted">Pix, cartão ou boleto. O acesso chega por e-mail na hora, sem reunião nem proposta.</p>
    </form>
  );
}
