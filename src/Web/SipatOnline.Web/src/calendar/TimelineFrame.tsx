import { useLayoutEffect, useRef, useState, type ReactNode } from 'react';
import type { CalendarYear } from '@/api';
import { cn } from '@/lib/utils';
import { whileBehind } from '@/ui/motion';
import { monthLabel } from './calendarWords';
import { arrivals, type Arrival } from './monthArrival';
import { daysOf } from './months';
import { dayWash, TimelineHead } from './TimelineHead';

/**
 * The ways a line is drawn, in words: the same ones the month uses for a company alone. The light part is the open
 * period, which goes on after the trainings until the company closes. A draft is in outline, and the
 * key says so when one is among the lines (`drafts`): the line itself is the only mark of it, so the name has all its room.
 */
export function TimelineKey({ drafts }: { drafts: boolean }) {
  return (
    <ul aria-label="Como ler a linha do tempo" className="m-0 flex list-none flex-wrap items-center gap-x-4 gap-y-1 p-0 text-xs text-muted-foreground">
      <li className="flex items-center gap-1.5"><span aria-hidden="true" className="h-2 w-5 rounded-full bg-primary" />Dia de treinamento</li>
      <li className="flex items-center gap-1.5"><span aria-hidden="true" className="h-2 w-5 rounded-full bg-primary/20" />Período aberto</li>
      {drafts && <li className="flex items-center gap-1.5"><span aria-hidden="true" className="h-2 w-5 rounded-full border border-dashed border-primary/55" />Rascunho</li>}
    </ul>
  );
}

/**
 * The timeline of a month: a line for each company, or for each training of one, along the days of the month. The
 * weekends and today run behind every line.
 *
 * It is as long as its lines: a month of five companies fits the window, and one of a hundred goes down the page, which
 * is how a long list is read in the least time. On a computer the days stay at the top of the window while the lines go
 * under them. Other lines start from their top: if the page was down the list, it comes back to where the timeline begins.
 *
 * `month` is the one the lines on the screen were read for: while another is on its way they stay, `behind`, under their
 * own days, and the ones of the other month come from the side that month is on.
 */
export function TimelineFrame({ month, today, year, counting = false, onDay, subject, behind, strip, foot, empty, children }: {
  month: string; today: string;
  /** The last year that came, for the line that counts who is in training on each day, when it is there (`counting`). */
  year: CalendarYear | null; counting?: boolean;
  /** Opens a day of the line that counts. */
  onDay?: (day: string) => void;
  /** What the lines are of (a month, a page of it, a search): when it changes they start from the top again. */
  subject: string;
  behind: boolean;
  /** What stands over the days: the company the lines are of. Without it the timeline has a title only for who does not see it. */
  strip?: ReactNode;
  /** What is under the lines: how to read them, and the way to the others. Nothing when there is no line to read. */
  foot: ReactNode;
  /** What is said in the place of the lines, when there is none. */
  empty?: ReactNode;
  children?: ReactNode;
}) {
  const frame = useRef<HTMLElement>(null);
  const [arrived, setArrived] = useState<{ month: string; way: Arrival | null }>({ month, way: null });
  if (arrived.month !== month) setArrived({ month, way: month > arrived.month ? 'next' : 'back' });
  useLayoutEffect(() => {
    const card = frame.current;
    if (card && card.getBoundingClientRect().top < 0) card.scrollIntoView({ behavior: 'instant', block: 'start' });
  }, [subject]);
  const days = daysOf(month);
  return (
    <section className="min-w-0 scroll-mt-[calc(var(--shell-top,0rem)+0.75rem)] overflow-clip rounded-[1.25rem] border border-edge bg-card [--gap:0.75rem] [--name:13rem] [--pad:1rem] [--tip:7.25rem] sm:[--pad:1.25rem] @max-[60rem]:[--name:10rem]" ref={frame}>
      {strip ?? <h2 className="sr-only" tabIndex={-1}>{`Linha do tempo de ${monthLabel(month)}`}</h2>}
      <TimelineHead counting={counting} days={days} onDay={onDay} today={today} year={year} />
      {empty
        ? <div className={cn('grid justify-items-center gap-2 px-(--pad) py-10 text-center short:py-7', whileBehind(behind))}>{empty}</div>
        : (
          <div className="relative">
            <div aria-hidden="true" className="pointer-events-none absolute inset-y-0 right-[calc(var(--pad)+var(--tip)+var(--gap))] left-[calc(var(--pad)+var(--name)+var(--gap))] grid @max-[57rem]:hidden" style={{ gridTemplateColumns: `repeat(${days.length}, minmax(0, 1fr))` }}>
              {days.map(day => <span className={cn(dayWash(day, today))} key={day} />)}
            </div>
            <ul aria-busy={behind} className={cn('relative m-0 grid list-none p-0 pt-1 pb-2', arrived.way && arrivals[arrived.way], whileBehind(behind))} key={month}>{children}</ul>
          </div>
        )}
      {foot && <footer className="flex flex-wrap items-center gap-x-6 gap-y-2 border-t border-edge px-(--pad) py-2.5">{foot}</footer>}
    </section>
  );
}
