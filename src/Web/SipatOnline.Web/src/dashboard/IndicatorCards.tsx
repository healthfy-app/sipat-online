import { CalendarClock, CheckCircle2, CircleDashed, PlayCircle, TriangleAlert, Users } from 'lucide-react';
import { dayAndMonth } from '@/trainings/dayOpening';
import { percentOf } from './dashboardText';
import SummaryCard from './SummaryCard';
import type { Standing } from './whereAreThey';

/** The numbers on top: of where each one is today in the training on screen, or of the status of each when there are several. */
export default function IndicatorCards({ standing, people, countOf, oneTraining, pendingPressed, onPending }: {
  standing: Standing | null; people: number; countOf: (status: string) => number; oneTraining: boolean; pendingPressed: boolean; onPending: () => void;
}) {
  const nextOpens = standing?.days.find(day => day.closed && day.opensOn)?.opensOn ?? null;
  return (
    <section aria-label="Indicadores de aprendizagem da empresa" className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,13.5rem),1fr))] gap-4 max-sm:grid-cols-2 max-sm:gap-3">
      {standing?.phase === 'before' ? <>
        <SummaryCard icon={Users} label="Recebem o treinamento" note="Ninguém tem dia aberto ainda" value={people.toLocaleString('pt-BR')} />
        {nextOpens && <SummaryCard icon={CalendarClock} label="Primeiro dia" note={`Abre em ${dayAndMonth(nextOpens)}, à meia-noite`} value={dayAndMonth(nextOpens)} />}
      </> : standing ? <>
        <SummaryCard icon={PlayCircle} label="Participaram" note={`${percentOf(standing.started, people)}% de quem recebe`} value={standing.started.toLocaleString('pt-BR')} />
        {standing.phase === 'running' && <SummaryCard icon={CheckCircle2} label="Em dia" note="Fizeram todos os dias já abertos" value={standing.upToDate.size.toLocaleString('pt-BR')} />}
        <SummaryCard icon={TriangleAlert} label="Pendentes" note="Começaram e têm dia aberto para terminar"
          onClick={standing.behind.size > 0 ? onPending : undefined} pressed={pendingPressed}
          tone={standing.behind.size > 0 ? 'warning' : undefined} value={standing.behind.size.toLocaleString('pt-BR')} />
        <SummaryCard icon={standing.phase === 'running' ? CircleDashed : CheckCircle2} label="Concluíram"
          note={standing.phase === 'running' && standing.days.at(-1)?.opensOn ? `O último dia abre em ${dayAndMonth(standing.days.at(-1)!.opensOn!)}` : `${percentOf(standing.completed, people)}% de quem recebe`}
          value={standing.completed.toLocaleString('pt-BR')} />
      </> : <>
        <SummaryCard icon={PlayCircle} label="Participaram" note={`${percentOf(countOf('completed') + countOf('in-progress'), people)}% de quem recebe`}
          value={(countOf('completed') + countOf('in-progress')).toLocaleString('pt-BR')} />
        <SummaryCard icon={CheckCircle2} label={oneTraining ? 'Concluíram' : 'Concluíram tudo'} note={`${percentOf(countOf('completed'), people)}% de quem recebe`}
          value={countOf('completed').toLocaleString('pt-BR')} />
        <SummaryCard icon={CircleDashed} label="Não começaram" note="Ainda não assistiram nenhum vídeo" value={countOf('not-started').toLocaleString('pt-BR')} />
      </>}
    </section>
  );
}
