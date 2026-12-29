import { ArrowRight } from 'lucide-react';
import { useCallback, useState } from 'react';
import { getCalendarDay, type CalendarChoice, type CalendarYear } from '@/api';
import { Button } from '@/components/ui/button';
import { ErrorNote } from '@/components/ui/note';
import { useLoaded } from '@/lib/useLoaded';
import { nextDayOf, presencesOf, type Presence, type Stage } from './calendarModel';
import { shortDay, weekdayAndDate } from './calendarWords';
import { CompanyLine, SidePanel } from './SidePanel';

/** How many companies of a group are named before the rest waits behind a button. */
const usual = 8;

const groups: { stage: Stage; name: string }[] = [
  { stage: 'starts', name: 'Começam' },
  { stage: 'ends', name: 'Terminam' },
  { stage: 'middle', name: 'No meio do treinamento' },
];

/** Until when a company is in training, seen from the day. */
function until(presence: Presence, day: string): string {
  if (presence.last !== day) return `até ${shortDay(presence.last)}`;
  return presence.stage === 'starts' ? 'só neste dia' : 'último dia';
}

function Group({ name, presences, day, onCompany }: { name: string; presences: Presence[]; day: string; onCompany: (id: string) => void }) {
  const [whole, setWhole] = useState(false);
  if (presences.length === 0) return null;
  const shown = whole ? presences : presences.slice(0, usual);
  return (
    <section className="grid gap-1">
      <h3 className="m-0 flex items-baseline gap-1.5 px-2 text-xs font-semibold text-muted-foreground"><span>{name}</span><span className="tabular-nums">{presences.length}</span></h3>
      <ul className="m-0 grid list-none p-0">
        {shown.map(presence => {
          const { company, trainings } = presence;
          return (
            <CompanyLine aside={until(presence, day)} company={company} key={company.id} onCompany={onCompany}
              note={<>
                {trainings.length === 1 ? <span data-no-translate>{trainings[0].title}</span> : <span>{`${trainings.length} treinamentos`}</span>}
                {trainings.every(training => !training.isOut) && <span> · rascunho</span>}
              </>} />
          );
        })}
      </ul>
      {presences.length > shown.length && <Button className="justify-self-start" onClick={() => setWhole(true)} size="sm" variant="ghost">{`Ver mais ${presences.length - shown.length}`}</Button>}
    </section>
  );
}

/** Who is in training on a day, by where each company is in its training: the names behind the number of the calendar. */
export function DayPanel({ day, choice, year, onDay, onCompany }: {
  day: string; choice: CalendarChoice; year: CalendarYear | null; onDay: (day: string) => void; onCompany: (id: string) => void;
}) {
  const { answer, down, load } = useLoaded(useCallback(() => getCalendarDay(day, choice), [day, choice]));
  const title = <span className="block first-letter:uppercase">{weekdayAndDate(day)}</span>;
  if (!answer) return <SidePanel note={down ? undefined : 'Carregando...'} title={title}><ErrorNote retry={load}>{down}</ErrorNote></SidePanel>;

  const presences = presencesOf(answer);
  const next = year && presences.length === 0 ? nextDayOf(year, day) : null;
  const count = presences.length;
  return (
    <SidePanel note={count === 0 ? 'Nenhuma empresa em treinamento' : count === 1 ? '1 empresa em treinamento' : `${count} empresas em treinamento`} title={title}>
      <ErrorNote retry={load}>{down}</ErrorNote>
      {groups.map(({ stage, name }) => <Group day={day} key={`${day}-${stage}`} name={name} onCompany={onCompany} presences={presences.filter(presence => presence.stage === stage)} />)}
      {next && <Button className="justify-self-start" onClick={() => onDay(next)} size="sm" variant="outline">{`Próximo dia com treinamento: ${shortDay(next)}`} <ArrowRight aria-hidden="true" /></Button>}
      {answer.onlyOpen > 0 && <p className="m-0 border-t border-edge px-2 pt-3 text-xs text-muted-foreground">
        {count === 0
          ? (answer.onlyOpen === 1 ? '1 empresa com treinamento ainda aberto' : `${answer.onlyOpen} empresas com treinamento ainda aberto`)
          : (answer.onlyOpen === 1 ? 'Mais 1 empresa com treinamento ainda aberto' : `Mais ${answer.onlyOpen} empresas com treinamento ainda aberto`)}
      </p>}
    </SidePanel>
  );
}
