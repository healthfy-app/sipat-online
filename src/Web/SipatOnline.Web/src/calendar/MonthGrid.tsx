import { useEffect, useLayoutEffect, useRef, useState, type KeyboardEvent } from 'react';
import type { CalendarCompanyDetail, CalendarYear } from '@/api';
import { addDays } from '@/access/dates';
import { cn } from '@/lib/utils';
import { whileBehind } from '@/ui/motion';
import { fullestOf, markOf, toneOf } from './calendarModel';
import { monthLabel, weekdays } from './calendarWords';
import { DayButton } from './DayButton';
import { arrivals, type Arrival } from './monthArrival';
import { densityFor, LinesKey, WeekLines, type Density } from './MonthLines';
import { monthOf, sameDayIn, weekdayOf, weeksOf } from './months';
import type { MonthLines } from './periodModel';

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

/**
 * What the days say of a company alone on the calendar. A light day is one of the open period: a training is still open
 * on it, or its trainings are over and the company has not closed yet.
 */
function CompanyKey({ closes }: { closes: boolean }) {
  return (
    <ul aria-label="Como ler o calendário" className="m-0 flex list-none flex-wrap items-center gap-x-4 gap-y-1 p-0 text-xs text-muted-foreground">
      <li className="flex items-center gap-1.5"><span aria-hidden="true" className="size-3 rounded-[4px] bg-primary" />Dia de treinamento</li>
      <li className="flex items-center gap-1.5"><span aria-hidden="true" className="size-3 rounded-[4px] bg-primary/14" />Período aberto</li>
      {closes && <li className="flex items-center gap-1.5"><span aria-hidden="true" className="size-2.5 rounded-full border-2 border-foreground" />Último dia aberto da empresa</li>}
    </ul>
  );
}

/** What the days of a month have over them: the lines that are drawn, and how each day makes room for them (see `DayButton`). */
interface OverDays { drawn: MonthLines | null; lined: Density | null }
const numbers: OverDays = { drawn: null, lined: null };

/**
 * The lines, as thick as the height of a week lets them be; the numbers, when not even the thinnest fit or there are no
 * lines to draw; and only the dates while it is not known which, so that numbers never give way to lines.
 */
function overDays(lines: MonthLines | null | undefined, weekHeight: number | null): OverDays {
  if (lines === null) return numbers;
  // a week that nothing has measured yet is taken to have room
  const lined = densityFor(lines?.lanes ?? 0, weekHeight ?? Infinity);
  return lines && !lined ? numbers : { drawn: lines ?? null, lined };
}

/**
 * A light line over each week, in the middle of the air that parts it from the one above. It rules apart the weeks of a
 * month that draws lines, whose days have nothing around them; in a month of numbers each day is a block, and it is not seen.
 */
const rule = 'before:pointer-events-none before:absolute before:inset-x-0 before:-top-[3px] before:h-px before:bg-edge/80 before:transition-opacity before:duration-150 sm:before:-top-1';

/** How tall a week of the month on the screen is, now and whenever the window changes; null while nothing has measured it. */
function useWeekHeight(month: string) {
  const weeks = useRef<HTMLDivElement>(null);
  const [height, setHeight] = useState<number | null>(null);
  useLayoutEffect(() => {
    const group = weeks.current;
    if (!group) return undefined;
    const measure = () => setHeight(group.firstElementChild?.getBoundingClientRect().height || null);
    measure();
    if (typeof ResizeObserver === 'undefined') return undefined;
    const watcher = new ResizeObserver(measure);
    watcher.observe(group);
    return () => watcher.disconnect();
    // the weeks of another month are another element
  }, [month]);
  return [weeks, height] as const;
}

/** How the month on the screen is read: by the days of a company alone, by the lines of its companies, or by its numbers. */
function MonthKey({ company, drawn, waits, onCompany, onLit }: {
  company: CalendarCompanyDetail | null; drawn: MonthLines | null;
  /** It is not known yet whether there are lines: the key waits, with its room kept. */
  waits: boolean;
  onCompany: (id: string) => void; onLit: (company: string | null) => void;
}) {
  if (company) return <CompanyKey closes={company.company.openUntil !== null} />;
  if (drawn) return <LinesKey lines={drawn.lines} onCompany={onCompany} onLit={onLit} />;
  return waits ? <p aria-hidden="true" className="m-0 h-4" /> : <ToneKey />;
}

/**
 * A month: how many companies are in training on each day or, with a company alone on the calendar, the days of that
 * company. One day of it is the stop of the Tab key, and the arrows walk from it; past the edge, the calendar moves to the
 * month the day is in.
 *
 * A month of few companies has, in the place of the numbers, a line for each one, from the day it comes to the calendar to
 * the day it leaves it (`lines`): the whole time of each company is seen in the weeks. They are as thick as the height of
 * a week lets them be; where not even thin ones fit, in a low window, the month says its numbers, and the timeline has the lines.
 *
 * Beside its panel (the page is the `@container` that says so) the month is as tall as the window leaves it, and its weeks
 * share that height: four, five or six of them, the calendar ends in the same place and the page does not move. `--around`
 * is what the page has above and below the weeks. Under the panel, on a phone, each week has its own height.
 *
 * A month that is asked for comes from its side; the one the arrows of the keyboard walk into is simply there, since a key
 * is pressed many times in a row.
 */
export function MonthGrid({ month, year, behind, today, chosen, company, lines, onOpen, onSeek, onCompany }: {
  month: string;
  /** Null while its numbers have not come: the days are already there. */
  year: CalendarYear | null;
  /** The numbers are the ones of before a change, and the new ones are on their way. */
  behind: boolean;
  today: string; chosen: string | null;
  /** The company alone on the calendar. */
  company: CalendarCompanyDetail | null;
  /**
   * A line for each company of the month, when they fit; null when they do not, and the days say their numbers. Left out
   * while it is not known which: the days wait with nothing on them, so numbers never give way to lines.
   */
  lines?: MonthLines | null;
  onOpen: (day: string) => void;
  /** A day of another month was asked for. */
  onSeek: (day: string) => void;
  /** A company was chosen in the key of the lines. */
  onCompany: (id: string) => void;
}) {
  const root = useRef<HTMLDivElement>(null);
  const [weeks, weekHeight] = useWeekHeight(month);
  const [lit, setLit] = useState<string | null>(null);
  const [walked, setWalked] = useState<string | null>(null);
  const wanted = useRef<string | null>(null);
  const [keyed, setKeyed] = useState<string | null>(null);
  const [shown, setShown] = useState<{ month: string; way: Arrival | null }>({ month, way: null });
  if (shown.month !== month) {
    setShown({ month, way: keyed === month ? null : month > shown.month ? 'next' : 'back' });
    setKeyed(null);
  }
  const cursor = [walked, chosen, today].find(day => day && monthOf(day) === month) ?? `${month}-01`;
  const counts = new Map(year?.days.map(day => [day.date, day.companies]));
  const fullest = fullestOf(year);
  const { drawn, lined } = company ? numbers : overDays(lines, weekHeight);
  // the company the pointer was on may not be among the lines any more, in another month: then no line steps back
  const litLine = drawn?.lines.some(line => line.period.company.id === lit) ? lit : null;
  // while the numbers of the year have not come nothing says what the month will draw: only the dates are there
  const ruled = lined !== null && year !== null;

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
    if (monthOf(next) === month) return;
    setKeyed(monthOf(next));
    onSeek(next);
  }

  return (
    <section className="grid min-w-0 content-start gap-3 rounded-[1.25rem] border border-edge bg-card p-3 [--around:27.5rem] sm:p-5 short:py-4 short:[--around:24rem]">
      <div aria-label={monthLabel(month)} className="grid gap-1 sm:gap-1.5" onKeyDown={walk} ref={root} role="grid">
        <div className="grid grid-cols-7 gap-1 pb-1 sm:gap-1.5" role="row">
          {weekdays.map(weekday => (
            <span aria-label={weekday.long} className="px-1.5 text-[0.6875rem] font-semibold uppercase tracking-[0.06em] text-ink-soft/70 max-sm:px-0 max-sm:text-center sm:px-2" key={weekday.long} role="columnheader">
              <span aria-hidden="true">{weekday.short}</span>
            </span>
          ))}
        </div>
        <div
          className={cn('flex flex-col gap-1 sm:gap-1.5 @min-[860px]:h-[clamp(12rem,calc(100dvh-var(--around)),34rem)]', shown.way && arrivals[shown.way], whileBehind(behind))}
          key={month}
          ref={weeks}
          role="rowgroup"
        >
          {weeksOf(month).map((days, index) => (
            <div className={cn('relative grid grid-cols-7 gap-1 max-sm:h-14 sm:gap-1.5 sm:@max-[860px]:h-[4.75rem] @min-[860px]:min-h-0 @min-[860px]:flex-1', rule, !ruled && 'before:opacity-0')} key={index} role="row">
              {days.map((day, weekday) => {
                if (!day) return <span key={weekday} role="gridcell" />;
                const count = counts.get(day) ?? 0;
                const mark = company ? markOf(company, day) : null;
                return (
                  <div className="@container min-w-0" key={day} role="gridcell">
                    <DayButton alone={company !== null} closes={mark?.closes ?? false} count={count} day={day} isChosen={day === chosen} isToday={day === today}
                      kind={mark?.kind ?? null} lined={lined} onOpen={onOpen} tabbable={day === cursor} tone={toneOf(count, fullest)} />
                  </div>
                );
              })}
              {drawn && lined && <WeekLines density={lined} lines={drawn.lines} lit={litLine} week={days} />}
            </div>
          ))}
        </div>
      </div>
      <MonthKey company={company} drawn={drawn} onCompany={onCompany} onLit={setLit} waits={lined !== null} />
    </section>
  );
}
