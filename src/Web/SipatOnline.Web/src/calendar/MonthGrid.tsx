import { useEffect, useRef, useState, type KeyboardEvent } from 'react';
import type { CalendarCompanyDetail, CalendarYear } from '@/api';
import { addDays } from '@/access/dates';
import { fullestOf, markOf, toneOf } from './calendarModel';
import { monthLabel, weekdays } from './calendarWords';
import { DayButton } from './DayButton';
import { monthOf, sameDayIn, weekdayOf, weeksOf } from './months';

/** Where each key takes the day in focus, as in any calendar: a day, a week, the ends of the week, a month, a year. */
function dayAfterKey(day: string, event: KeyboardEvent): string | null {
  switch (event.key) {
    case 'ArrowLeft': return addDays(day, -1);
    case 'ArrowRight': return addDays(day, 1);
    case 'ArrowUp': return addDays(day, -7);
    case 'ArrowDown': return addDays(day, 7);
    case 'Home': return addDays(day, -weekdayOf(day));
    case 'End': return addDays(day, 6 - weekdayOf(day));
    case 'PageUp': return sameDayIn(day, event.shiftKey ? -12 : -1);
    case 'PageDown': return sameDayIn(day, event.shiftKey ? 12 : 1);
    default: return null;
  }
}

/** The greens of the days, from few companies to many. */
function ToneKey() {
  return (
    <p className="m-0 flex items-center gap-1.5 text-xs text-muted-foreground">
      <span>Menos empresas</span>
      {['bg-primary/10', 'bg-primary/22', 'bg-primary/36', 'bg-primary/52'].map(tone => <span aria-hidden="true" className={`size-3 rounded-[4px] ${tone}`} key={tone} />)}
      <span>Mais empresas</span>
    </p>
  );
}

/** What the days say of a company alone on the calendar. */
function CompanyKey({ closes }: { closes: boolean }) {
  return (
    <ul aria-label="Como ler o calendário" className="m-0 flex list-none flex-wrap items-center gap-x-4 gap-y-1 p-0 text-xs text-muted-foreground">
      <li className="flex items-center gap-1.5"><span aria-hidden="true" className="size-3 rounded-[4px] bg-primary" />Dia de treinamento</li>
      <li className="flex items-center gap-1.5"><span aria-hidden="true" className="size-3 rounded-[4px] bg-primary/14" />Treinamento aberto</li>
      {closes && <li className="flex items-center gap-1.5"><span aria-hidden="true" className="size-2.5 rounded-full border-2 border-foreground" />Último dia aberto da empresa</li>}
    </ul>
  );
}

/**
 * A month: how many companies are in training on each day or, with a company alone on the calendar, the days of that
 * company. One day of it is the stop of the Tab key, and the arrows walk from it; past the edge, the calendar moves to the
 * month the day is in.
 */
export function MonthGrid({ month, year, today, chosen, company, onOpen, onSeek }: {
  month: string;
  /** Null while its numbers have not come: the days are already there. */
  year: CalendarYear | null;
  today: string; chosen: string | null;
  /** The company alone on the calendar. */
  company: CalendarCompanyDetail | null;
  onOpen: (day: string) => void;
  /** A day of another month was asked for. */
  onSeek: (day: string) => void;
}) {
  const root = useRef<HTMLDivElement>(null);
  const [walked, setWalked] = useState<string | null>(null);
  const wanted = useRef<string | null>(null);
  const cursor = [walked, chosen, today].find(day => day && monthOf(day) === month) ?? `${month}-01`;
  const counts = new Map(year?.days.map(day => [day.date, day.companies]));
  const fullest = fullestOf(year);

  // the day the arrows asked for takes the focus once it is on the screen, which may be of a month that has just come in
  useEffect(() => {
    if (!wanted.current) return;
    const day = root.current?.querySelector<HTMLElement>(`[data-day="${wanted.current}"]`);
    if (!day) return;
    wanted.current = null;
    day.focus();
  });

  function walk(event: KeyboardEvent) {
    const from = (event.target as HTMLElement).dataset.day;
    const next = from ? dayAfterKey(from, event) : null;
    if (!next) return;
    event.preventDefault();
    wanted.current = next;
    setWalked(next);
    if (monthOf(next) !== month) onSeek(next);
  }

  return (
    <section className="grid min-w-0 content-start gap-3 rounded-[1.25rem] border border-edge bg-card p-3 sm:p-5">
      <div aria-label={monthLabel(month)} className="grid gap-1 sm:gap-1.5" onKeyDown={walk} ref={root} role="grid">
        <div className="grid grid-cols-7 gap-1 pb-1 sm:gap-1.5" role="row">
          {weekdays.map(weekday => (
            <span aria-label={weekday.long} className="px-1.5 text-[0.6875rem] font-semibold uppercase tracking-[0.06em] text-ink-soft/70 max-sm:px-0 max-sm:text-center sm:px-2" key={weekday.long} role="columnheader">
              <span aria-hidden="true">{weekday.short}</span>
            </span>
          ))}
        </div>
        {weeksOf(month).map((days, index) => (
          <div className="grid h-14 grid-cols-7 gap-1 sm:h-[4.75rem] sm:gap-1.5" key={index} role="row">
            {days.map((day, weekday) => {
              if (!day) return <span key={weekday} role="gridcell" />;
              const count = counts.get(day) ?? 0;
              const mark = company ? markOf(company, day) : null;
              return (
                <div className="min-w-0" key={day} role="gridcell">
                  <DayButton alone={company !== null} closes={mark?.closes ?? false} count={count} day={day} isChosen={day === chosen} isToday={day === today}
                    kind={mark?.kind ?? null} onOpen={onOpen} tabbable={day === cursor} tone={toneOf(count, fullest)} />
                </div>
              );
            })}
          </div>
        ))}
      </div>
      {company ? <CompanyKey closes={company.company.openUntil !== null} /> : <ToneKey />}
    </section>
  );
}
