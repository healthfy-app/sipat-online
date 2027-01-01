import { CalendarClock, CheckCircle2, CircleDashed, PlayCircle, TriangleAlert, Users } from 'lucide-react';
import { whole } from '@/lib/format';
import { dayAndMonth } from '@/trainings/dayOpening';
import { percentOf } from './dashboardText';
import { situationKey, type PeopleGroups } from './drill/peopleGroups';
import SummaryCard from './SummaryCard';
import type { Standing } from './whereAreThey';

/** The numbers on top: of where each one is today in the training on screen, or of the status of each when there are several. */
export default function IndicatorCards({ standing, people, groups, onOpen }: {
  standing: Standing | null; people: number; groups: PeopleGroups; onOpen: (key: string) => void;
}) {
  const nextOpens = standing?.days.find(day => day.closed && day.opensOn)?.opensOn ?? null;
  const lastOpens = standing?.phase === 'running' ? standing.days.at(-1)?.opensOn : null;
  const countOf = (key: string) => groups.get(key)?.people.size ?? 0;
  /** A card of people: how many are in the group, what is said of them, and the way to who they are. */
  const card = (key: string) => ({
    label: groups.get(key)?.title ?? '', note: groups.get(key)?.note ?? `${percentOf(countOf(key), people)}% de quem recebe`,
    value: whole(countOf(key)), onClick: countOf(key) > 0 ? () => onOpen(key) : undefined,
  });
  return (
    <section aria-label="Indicadores de aprendizagem da empresa" className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,13.5rem),1fr))] gap-4 max-sm:grid-cols-2 max-sm:gap-3">
      {standing?.phase === 'before' ? <>
        <SummaryCard {...card('recebem')} icon={Users} note="Ninguém tem dia aberto ainda" />
        {nextOpens && <SummaryCard icon={CalendarClock} label="Primeiro dia" note={`Abre em ${dayAndMonth(nextOpens)}, à meia-noite`} value={dayAndMonth(nextOpens)} />}
      </> : standing ? <>
        <SummaryCard {...card('participaram')} icon={PlayCircle} />
        {standing.phase === 'running' && <SummaryCard {...card(situationKey('ok'))} icon={CheckCircle2} />}
        <SummaryCard {...card(situationKey('behind'))} icon={TriangleAlert} tone={standing.behind.size > 0 ? 'warning' : undefined} />
        <SummaryCard {...card('concluiram')} icon={standing.phase === 'running' ? CircleDashed : CheckCircle2}
          {...(lastOpens && { note: `O último dia abre em ${dayAndMonth(lastOpens)}` })} />
      </> : <>
        <SummaryCard {...card('participaram')} icon={PlayCircle} />
        <SummaryCard {...card('concluiram')} icon={CheckCircle2} />
        <SummaryCard {...card(situationKey('not-started'))} icon={CircleDashed} />
      </>}
    </section>
  );
}
