import { useEffect, useRef, useState, type CSSProperties, type KeyboardEvent, type MouseEvent } from 'react';
import { addDays } from '@/access/dates';
import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';
import type { Layout } from './calendarModel';
import type { Density, Span } from './calendarView';
import { MonthCard, type OpenStretch } from './MonthCard';
import { monthOf, monthStart, sameDayIn, weekdayOf } from './months';

/** How many months stand side by side, by the room the calendar itself has (and not the window: the menu takes its part). */
const columns: Record<Span, string> = {
  1: 'grid-cols-1',
  3: 'grid-cols-1 @min-[700px]:grid-cols-2 @min-[1060px]:grid-cols-3',
  6: 'grid-cols-1 @min-[700px]:grid-cols-2 @min-[1060px]:grid-cols-3',
  12: 'grid-cols-1 @min-[520px]:grid-cols-2 @min-[860px]:grid-cols-3 @min-[1220px]:grid-cols-4',
};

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

/**
 * The months, side by side. One day of them is the stop of the Tab key, and the arrows walk from it; past the edge, the
 * calendar itself moves to the month the day is in. The pointer over a line lights its company up in every month.
 */
export function CalendarMonths({ layout, span, density, today, paints, lit, stretch, busy, onLight, onOpen, onSeek }: {
  layout: Layout; span: Span; density: Density; today: string; paints: ReadonlyMap<string, CSSProperties>;
  lit: string | null;
  /** The days the company in focus stays open after its training. */
  stretch: OpenStretch | null;
  busy: boolean;
  onLight: (company: string | null) => void; onOpen: (day: string) => void;
  /** A day outside these months was asked for: show the months it is in. */
  onSeek: (day: string) => void;
}) {
  const root = useRef<HTMLDivElement>(null);
  const [chosen, setChosen] = useState<string | null>(null);
  const wanted = useRef<string | null>(null);
  const months = layout.months.map(sheet => sheet.month);
  const isShown = (day: string | null): day is string => day !== null && months.includes(monthOf(day));
  const cursor = isShown(chosen) ? chosen : isShown(today) ? today : monthStart(months[0]);

  // the day the arrows asked for takes the focus once it is on the screen, which may be a month that has just come in
  useEffect(() => {
    if (!wanted.current) return;
    const day = root.current?.querySelector<HTMLElement>(`[data-day="${wanted.current}"]`);
    if (!day) return;
    wanted.current = null;
    day.focus();
  });

  function walk(event: KeyboardEvent) {
    const from = (event.target as HTMLElement).closest<HTMLElement>('[data-day]')?.dataset.day;
    const next = from ? dayAfterKey(from, event) : null;
    if (!next) return;
    event.preventDefault();
    wanted.current = next;
    setChosen(next);
    if (!isShown(next)) onSeek(next);
  }

  const companyAt = (event: MouseEvent) => (event.target as HTMLElement).closest<HTMLElement>('[data-company]')?.dataset.company ?? null;

  return (
    <div className="@container">
      <div
        aria-busy={busy}
        className={cn('grid gap-4 transition-opacity duration-200', columns[span], cascade, busy && 'opacity-60 delay-200')}
        onFocus={event => { const day = (event.target as HTMLElement).dataset.day; if (day) setChosen(day); }}
        onKeyDown={walk}
        onMouseLeave={() => onLight(null)}
        onMouseOver={event => onLight(companyAt(event))}
        ref={root}
      >
        {layout.months.map(sheet => (
          <MonthCard cursor={monthOf(cursor) === sheet.month ? cursor : null} density={density} hasMore={layout.hasMore} key={sheet.month}
            lit={lit} onOpen={onOpen} paints={paints} sheet={sheet} stretch={stretch} today={today} />
        ))}
      </div>
    </div>
  );
}
