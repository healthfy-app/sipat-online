import type { ReactNode } from 'react';
import type { CalendarYear } from '@/api';
import { CountUp } from '@/components/ui/count-up';
import { Hero, HeroCopy, heroEyebrow, HeroLead, HeroStats, heroTitle } from '@/components/ui/hero';
import { plural } from '@/lib/format';
import { cn } from '@/lib/utils';
import { whileBehind } from '@/ui/motion';

/**
 * The top of the calendar: its year in numbers and, under them, the bar that moves it (its `children`), in the same white
 * box. The numbers of the year before stay while the ones of another year come, and run from one to the other. In a low
 * window the box gives up some of its air, so that the month under it fits. The bar is never wider than the box: on a
 * phone, the name of a company alone on the calendar is cut to leave room for what is beside it.
 */
export function CalendarHero({ year, behind, children }: {
  /** The last year that came; null while none has. */
  year: CalendarYear | null;
  /** Its numbers are of before a change, and the new ones are on their way. */
  behind: boolean;
  children: ReactNode;
}) {
  return (
    <Hero className="gap-y-0 short:py-2.5">
      <HeroCopy className="pb-[0.9rem] short:pb-2.5">
        <p className={heroEyebrow}>Operação da plataforma</p>
        <h1 className={heroTitle}>Calendário de treinamentos</h1>
        <HeroLead>{year ? `${plural(year.trainings, 'treinamento', 'treinamentos')} de ${plural(year.companies, 'empresa', 'empresas')} em ${year.year}` : 'Carregando o calendário...'}</HeroLead>
        {year && <HeroStats aria-label="Resumo do calendário" className={cn(whileBehind(behind), 'max-sm:[&_li:last-child]:hidden')}>
          <li><strong><CountUp value={year.companies} /></strong> {year.companies === 1 ? 'empresa' : 'empresas'}</li>
          <li><strong><CountUp value={year.trainings} /></strong> {year.trainings === 1 ? 'treinamento' : 'treinamentos'}</li>
          <li>{`em ${year.year}`}</li>
        </HeroStats>}
      </HeroCopy>
      <div className="flex min-w-0 flex-[0_0_100%] flex-wrap items-center justify-between gap-x-4 gap-y-2.5 border-t border-edge pt-[0.9rem] short:pt-2.5">{children}</div>
    </Hero>
  );
}
