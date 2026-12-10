import { container } from '../components/ui';
import { cn } from '../lib/cn';

const figures = [
  { value: '300+', label: 'vídeos prontos de SIPAT, saúde e segurança' },
  { value: '200+', label: 'jogos prontos para colocar entre os vídeos' },
  { value: '7', label: 'tipos de jogo, em três níveis' },
  { value: '100%', label: 'no celular, sem instalar nada' },
];

/** What is ready on day one, in four numbers that stand still: a hairline over each, no counting up. */
export function Numbers() {
  return (
    <section aria-label="A SIPAT Online em números" className="border-b border-hairline bg-surface">
      <dl className={cn(container, 'grid grid-cols-2 gap-x-8 gap-y-10 py-12 lg:grid-cols-4 lg:py-14')}>
        {figures.map(figure => (
          <div key={figure.label} className="flex flex-col gap-2.5 border-t border-line pt-5">
            <dt className="order-2 max-w-[230px] text-[15px] leading-snug text-muted">{figure.label}</dt>
            <dd className="order-1 font-display text-[clamp(2rem,3.2vw,2.75rem)] font-bold leading-none tracking-[-0.03em] text-ink tabular-nums">{figure.value}</dd>
          </div>
        ))}
      </dl>
    </section>
  );
}
