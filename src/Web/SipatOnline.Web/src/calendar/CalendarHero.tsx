import type { ReactNode } from 'react';
import type { CalendarYear } from '@/api';
import { CountUp } from '@/components/ui/count-up';
import { Hero, HeroCopy, heroEyebrow, HeroLead, HeroStats, heroTitle } from '@/components/ui/hero';
import { plural } from '@/lib/format';

/** The top of the calendar: its year in numbers and, under them, the bar that moves it (its `children`), in the same white box. */
export function CalendarHero({ year, children }: {
  /** Null while the first answer has not come. */
  year: CalendarYear | null;
  children: ReactNode;
}) {
  return (
    <Hero className="gap-y-0">
      <HeroCopy className="pb-[0.9rem]">
        <p className={heroEyebrow}>Operação da plataforma</p>
        <h1 className={heroTitle}>Calendário de treinamentos</h1>
        <HeroLead>{year ? `${plural(year.trainings, 'treinamento', 'treinamentos')} de ${plural(year.companies, 'empresa', 'empresas')} em ${year.year}` : 'Carregando o calendário...'}</HeroLead>
        {year && <HeroStats aria-label="Resumo do calendário">
          <li><strong><CountUp value={year.companies} /></strong> {year.companies === 1 ? 'empresa' : 'empresas'}</li>
          <li><strong><CountUp value={year.trainings} /></strong> {year.trainings === 1 ? 'treinamento' : 'treinamentos'}</li>
          <li>{`em ${year.year}`}</li>
        </HeroStats>}
      </HeroCopy>
      <div className="flex flex-[0_0_100%] flex-wrap items-center justify-between gap-x-4 gap-y-2.5 border-t border-edge pt-[0.9rem]">{children}</div>
    </Hero>
  );
}
