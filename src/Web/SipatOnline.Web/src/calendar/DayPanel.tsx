import { ArrowRight, ChevronLeft, ChevronRight } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { getCalendarDay, type CalendarChoice, type CalendarCompany, type CalendarYear } from '@/api';
import { Button } from '@/components/ui/button';
import { ErrorNote } from '@/components/ui/note';
import { DrillText } from '@/drill/DrillNumber';
import { useKeptAnswers } from '@/lib/useKeptAnswers';
import { companiesOn, earlierDayOf, nextDayOf, presencesOf, type Presence, type Stage } from './calendarModel';
import { shortDay, weekdayAndDate } from './calendarWords';
import { CompanyLine, SidePanel, Waiting } from './SidePanel';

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

/** The companies that only have a training open on the day. They come into sight: with many in training they are under them all. */
function OnlyOpen({ companies, onCompany }: { companies: CalendarCompany[]; onCompany: (id: string) => void }) {
  const section = useRef<HTMLElement>(null);
  useEffect(() => { section.current?.scrollIntoView?.({ block: 'nearest' }); }, []);
  return (
    <section className="grid gap-1" ref={section}>
      <h3 className="m-0 px-2 text-xs font-semibold text-muted-foreground">Com treinamento ainda aberto</h3>
      <ul className="m-0 grid list-none p-0">{companies.map(company => <CompanyLine company={company} key={company.id} onCompany={onCompany} />)}</ul>
    </section>
  );
}

/** From a day to the one with training before it, and to the one after: the days with nobody are passed over. */
function Steps({ earlier, next, onDay }: { earlier: string | null; next: string | null; onDay: (day: string) => void }) {
  const before = earlier ? `Dia anterior com treinamento, ${shortDay(earlier)}` : 'Dia anterior com treinamento';
  const after = next ? `Dia seguinte com treinamento, ${shortDay(next)}` : 'Dia seguinte com treinamento';
  return (
    <div className="-mt-1 -mr-1.5 flex shrink-0 gap-0.5">
      <Button aria-label={before} disabled={!earlier} onClick={() => earlier && onDay(earlier)} size="icon-sm" title={before} variant="ghost"><ChevronLeft /></Button>
      <Button aria-label={after} disabled={!next} onClick={() => next && onDay(next)} size="icon-sm" title={after} variant="ghost"><ChevronRight /></Button>
    </div>
  );
}

/** Under the date: how many companies the day has, as soon as that is known, and that it is today when it is. */
function counted(count: number | null, isToday: boolean, down: string) {
  if (count === null) return down ? null : <Waiting>Carregando...</Waiting>;
  return (
    <>
      {isToday && <><span className="font-semibold text-forest">Hoje</span><span aria-hidden="true"> · </span></>}
      {count === 0 ? 'Nenhuma empresa em treinamento' : count === 1 ? '1 empresa em treinamento' : `${count} empresas em treinamento`}
    </>
  );
}

/** How many companies have a training open on the day and none held on it: said under the ones in training, or alone. */
function stillOpen(open: number, alone: boolean): string | null {
  if (open === 0) return null;
  if (alone) return open === 1 ? '1 empresa com treinamento ainda aberto' : `${open} empresas com treinamento ainda aberto`;
  return open === 1 ? 'Mais 1 empresa com treinamento ainda aberto' : `Mais ${open} empresas com treinamento ainda aberto`;
}

/** That line, which names the companies when it is asked: the day is of who is in training on it. */
function StillOpen({ alone, naming, companies, onName }: { alone: boolean; naming: boolean; companies: number; onName: () => void }) {
  const said = stillOpen(companies, alone);
  return said && <p className="m-0 px-2 text-xs"><DrillText onOpen={onName} pressed={naming} says="Ver quais são">{said}</DrillText></p>;
}

/**
 * Who is in training on a day, by where each company is in its training: the names behind the number of the calendar.
 *
 * Going from a day to another never empties the panel. Its head changes at once, since the year already says how many
 * companies the day has; the names of the day before stay until the ones of the new day come, and a day that was already
 * seen is there at once.
 */
export function DayPanel({ day, today, choice, year, onDay, onCompany }: {
  day: string; today: string; choice: CalendarChoice;
  /** The year in numbers; null while it has not come. */
  year: CalendarYear | null;
  onDay: (day: string) => void; onCompany: (id: string) => void;
}) {
  const { answer, behind, down, load } = useKeptAnswers(`${day} ${choice.drafts} ${choice.demos}`, useCallback(() => getCalendarDay(day, choice), [day, choice]));
  // a day that did not come says why, in the place of the companies of another day
  const detail = down && behind ? null : answer;
  const [opened, setOpened] = useState<string | null>(null);
  const naming = detail !== null && opened === detail.day && detail.onlyOpen.length > 0;
  const presences = detail ? presencesOf(detail) : [];
  const own = detail !== null && !behind;
  const count = own ? presences.length : companiesOn(year, day);
  const next = year && nextDayOf(year, day);

  const names = detail && presences.length > 0
    ? groups.map(({ stage, name }) => <Group day={detail.day} key={`${detail.day}-${stage}`} name={name} onCompany={onCompany} presences={presences.filter(presence => presence.stage === stage)} />)
    : null;
  const onward = own && presences.length === 0 && next
    ? <Button className="justify-self-start" onClick={() => onDay(next)} size="sm" variant="outline">{`Próximo dia com treinamento: ${shortDay(next)}`} <ArrowRight aria-hidden="true" /></Button>
    : null;
  return (
    <SidePanel
      behind={behind}
      foot={detail && detail.onlyOpen.length > 0 && <StillOpen alone={presences.length === 0} companies={detail.onlyOpen.length} naming={naming} onName={() => setOpened(naming ? null : detail.day)} />}
      note={counted(count, day === today, down)}
      subject={detail?.day}
      title={<span className="block first-letter:uppercase">{weekdayAndDate(day)}</span>}
      tools={<Steps earlier={year && earlierDayOf(year, day)} next={next} onDay={onDay} />}
    >
      {down ? <ErrorNote retry={load}>{down}</ErrorNote> : null}
      {names}
      {naming && <OnlyOpen companies={detail.onlyOpen} key={detail.day} onCompany={onCompany} />}
      {onward}
    </SidePanel>
  );
}
