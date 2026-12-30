import { useRef } from 'react';
import type { CalendarChoice, CalendarCompanyDetail, CalendarYear } from '@/api';
import { cn } from '@/lib/utils';
import { dayBeside } from './calendarModel';
import { CompanyPanel } from './CompanyPanel';
import { DayPanel } from './DayPanel';
import { MonthGrid } from './MonthGrid';
import { monthOf } from './months';
import type { MonthLines } from './periodModel';
import { SearchPanel } from './SearchPanel';
import { SidePanel } from './SidePanel';

/** The company alone on the calendar, as the month and its panel need it. */
export interface AloneOnBoard {
  /** Null while it has not come. */
  detail: CalendarCompanyDetail | null;
  down: string; onRetry: () => unknown; onLeave: () => void;
}

/**
 * The month in weeks and, beside it, who is in training on the day chosen, the company alone on the calendar, or what a
 * search found. On a computer the two fit the window, whatever its height: the page does not scroll, the names of a full
 * day do, inside the panel. On a phone the panel is under the month, and choosing a day takes the page to it.
 */
export function MonthBoard({ month, today, year, behind, choice, day, search, alone, lines, onOpen, onMonth, onCompany }: {
  month: string; today: string;
  /** The year of the month in numbers; null until it comes. */
  year: CalendarYear | null;
  behind: boolean; choice: CalendarChoice;
  /** The day the address asks for. */
  day: string | null;
  search: string;
  /** The company alone on the calendar; null with every company on it. */
  alone: AloneOnBoard | null;
  /** The lines of the companies over the weeks: see `MonthGrid`. */
  lines: MonthLines | null | undefined;
  onOpen: (day: string) => void;
  onMonth: (month: string) => void;
  /** A company was chosen; `byName` when a search found it, and it may have nothing in this month. */
  onCompany: (id: string, byName?: boolean) => void;
}) {
  const side = useRef<HTMLDivElement>(null);
  const chosen = dayBeside(month, day, today, year);
  const open = (next: string) => {
    onOpen(next);
    // on a phone what the day has is under the calendar: the page goes to it, at once, as drawing the day stops a smooth way there
    window.requestAnimationFrame(() => {
      const under = side.current;
      if (under && under.getBoundingClientRect().top > window.innerHeight - 160) under.scrollIntoView({ behavior: 'instant', block: 'start' });
    });
  };

  const panel = () => {
    if (search) return <SearchPanel choice={choice} onCompany={id => onCompany(id, true)} search={search} />;
    if (alone) return <CompanyPanel detail={alone.detail} down={alone.down} onDay={held => onMonth(monthOf(held))} onLeave={alone.onLeave} onRetry={alone.onRetry} />;
    if (chosen) return <DayPanel choice={choice} day={chosen} onCompany={id => onCompany(id)} onDay={open} today={today} year={year} />;
    return <SidePanel note="Escolha um dia para ver as empresas." title="Dia" />;
  };

  return (
    <div className="grid items-start gap-4 @min-[860px]:grid-cols-[minmax(0,1fr)_22rem] @min-[860px]:items-stretch">
      <MonthGrid behind={behind} chosen={alone ? null : chosen} company={alone?.detail ?? null} lines={alone ? null : lines} month={month} onCompany={id => onCompany(id)}
        onOpen={open} onSeek={sought => onMonth(monthOf(sought))} today={today} year={alone ? null : year} />
      <div className={cn('relative min-w-0 scroll-mt-20', search && '@max-[860px]:order-first')} ref={side}>
        <div className="@min-[860px]:absolute @min-[860px]:inset-0 @min-[860px]:flex @min-[860px]:flex-col">{panel()}</div>
      </div>
    </div>
  );
}
