import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { CountUp, Reveal } from '../lib/motion';

const figures = [
  { to: 200, suffix: '+', label: 'vídeos prontos para serem usados' },
  { to: 200, suffix: '+', label: 'jogos prontos para colocar entre os vídeos' },
  { to: 12, suffix: '', label: 'tipos de jogo, em três níveis' },
  { to: 100, suffix: '%', label: 'online, não necessita instalação de aplicativos' },
];

export function Numbers() {
  return (
    <section aria-label="A SIPAT Online em números" className="border-b border-hairline bg-surface">
      <div className={cn(container, 'grid grid-cols-2 gap-x-6 gap-y-10 py-14 lg:grid-cols-4 lg:py-16')}>
        {figures.map((figure, index) => (
          <Reveal key={figure.label} delay={index * 90} className="flex flex-col gap-2 border-l-2 border-signal pl-5">
            <span className="font-display text-[clamp(2.75rem,5vw,4rem)] font-extrabold leading-none tracking-[-0.04em] text-ink">
              <CountUp to={figure.to} suffix={figure.suffix} />
            </span>
            <span className="max-w-[230px] text-[15px] font-semibold leading-snug text-muted">{figure.label}</span>
          </Reveal>
        ))}
      </div>
    </section>
  );
}
