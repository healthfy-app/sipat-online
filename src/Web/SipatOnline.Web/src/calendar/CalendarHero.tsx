import type { ReactNode } from 'react';
import { CountUp } from '@/components/ui/count-up';
import { Hero, HeroCopy, heroEyebrow, HeroLead, HeroStats, heroTitle } from '@/components/ui/hero';
import { plural } from '@/lib/format';
import type { Tally } from './calendarModel';

/**
 * The top of the calendar: what the months on the screen hold, in numbers, and under them the bar that moves the
 * calendar (its `children`), in the same white box.
 */
export function CalendarHero({ tally, isToday, children }: {
  /** Null while the first answer has not come. */
  tally: Tally | null;
  /** Today is among the months shown: only then does "abertos hoje" say something about them. */
  isToday: boolean;
  children: ReactNode;
}) {
  return (
    <Hero className="gap-y-0">
      <HeroCopy className="pb-[0.9rem]">
        <p className={heroEyebrow}>Operação da plataforma</p>
        <h1 className={heroTitle}>Calendário de treinamentos</h1>
        <HeroLead>{tally
          ? `${plural(tally.trainings, 'treinamento', 'treinamentos')} de ${plural(tally.companies, 'empresa', 'empresas')} nos meses mostrados`
          : 'Carregando o calendário...'}</HeroLead>
        {tally && <HeroStats aria-label="Resumo do calendário">
          <li><strong><CountUp value={tally.companies} /></strong> {tally.companies === 1 ? 'empresa' : 'empresas'}</li>
          <li><strong><CountUp value={tally.trainings} /></strong> {tally.trainings === 1 ? 'treinamento' : 'treinamentos'}</li>
          {isToday && tally.openToday > 0 && <li><strong><CountUp value={tally.openToday} /></strong> {tally.openToday === 1 ? 'aberto hoje' : 'abertos hoje'}</li>}
        </HeroStats>}
      </HeroCopy>
      <div className="flex flex-[0_0_100%] flex-wrap items-center justify-between gap-x-4 gap-y-2.5 border-t border-edge pt-[0.9rem]">{children}</div>
    </Hero>
  );
}
