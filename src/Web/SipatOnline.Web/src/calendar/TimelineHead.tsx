import type { CalendarYear } from '@/api';
import { whole } from '@/lib/format';
import { cn } from '@/lib/utils';
import { fullestOf, toneOf, type Tone } from './calendarModel';
import { weekdayAndDay } from './calendarWords';
import { weekdayOf } from './months';

/**
 * The columns every line of the timeline is on: who it is of, the days of the month, until when it goes.
 *
 * They stand side by side while a day has room for its number and its count, which is from 57rem of timeline on (a
 * window of about 1250px). Narrower than that, the days take the whole width and the name goes over them; under 40rem,
 * a phone, a day is too narrow for a number, and only one a week is written.
 */
export const timelineColumns = 'grid grid-cols-[var(--name)_minmax(0,1fr)_var(--tip)] items-center gap-x-(--gap) px-(--pad)';

/** What a day is in every line under it: of a weekend, or today. The other days have nothing behind them. */
export const dayWash = (day: string, today: string): string | false =>
  (day === today ? 'bg-primary/10' : (weekdayOf(day) === 0 || weekdayOf(day) === 6) && 'bg-muted/70');

/** The greens of a count, from nobody to the fullest day of the year: the same ones the month has. */
const fills: Record<Tone, string> = { 0: '', 1: 'bg-primary/10', 2: 'bg-primary/22', 3: 'bg-primary/36', 4: 'bg-primary/52' };

/** A count is written as large as the room of a day lets it. */
const sizeOf = (count: number): string => (count > 999 ? 'text-[0.5625rem]' : count > 99 ? 'text-[0.625rem]' : 'text-[0.6875rem]');

/** On a phone a day is too narrow for its number: only one a week is written, and today, with room around it. */
const fitsAPhone = (place: number, today: number): boolean => place === today || (place % 7 === 0 && Math.abs(place - today) > 1);

const saidOf = (count: number): string => (count === 1 ? '1 empresa em treinamento' : `${count} empresas em treinamento`);

/**
 * The head of the timeline: the days of the month and, under them, how many companies are in training on each one, in the
 * greens of the month. On a computer it stays at the top of the window while the lines go under it, below what the
 * shell keeps there (`--shell-top`).
 */
export function TimelineHead({ days, today, year, counting }: {
  days: string[]; today: string;
  /** The last year that came, which the counts are read from: a day of another year has none. */
  year: CalendarYear | null;
  /** The line that counts is there. It is not when the lines under it are only some of the month's, or of one company. */
  counting: boolean;
}) {
  const columns = { gridTemplateColumns: `repeat(${days.length}, minmax(0, 1fr))` };
  const counts = new Map(year?.days.map(day => [day.date, day.companies]));
  const fullest = fullestOf(year);
  const todayAt = days.indexOf(today);
  return (
    <div className="z-10 grid border-b border-edge/70 bg-card pt-3 pb-1 @min-[57rem]:sticky @min-[57rem]:top-[calc(var(--shell-top,0rem)+0.25rem)]">
      <div className={cn(timelineColumns, '@max-[57rem]:grid-cols-1')}>
        <span className="@max-[57rem]:hidden" />
        <div aria-hidden="true" className="grid" style={columns}>
          {days.map((day, place) => (
            <span className={cn('grid h-6 place-items-center rounded-t-[5px] text-[0.6875rem] tabular-nums text-muted-foreground', dayWash(day, today), !fitsAPhone(place, todayAt) && '@max-[40rem]:text-transparent')} key={day}>
              {day === today ? <span className="grid h-5 min-w-5 place-items-center rounded-full bg-forest px-1 font-bold text-white">{place + 1}</span> : place + 1}
            </span>
          ))}
        </div>
        <span className="@max-[57rem]:hidden" />
      </div>
      {counting && (
        <div className={cn(timelineColumns, '@max-[57rem]:grid-cols-1')}>
          <span className="truncate text-xs text-muted-foreground @max-[57rem]:pb-1">Em treinamento</span>
          <div className="grid" style={columns}>
            {days.map(day => {
              const count = counts.get(day) ?? 0;
              return (
                <span className={cn('grid h-7 items-center', dayWash(day, today))} key={day} title={count > 0 ? `${weekdayAndDay(day)}: ${saidOf(count)}` : undefined}>
                  <span className={cn('mx-px grid h-[1.375rem] place-items-center rounded-[5px] font-semibold tabular-nums @max-[40rem]:text-transparent', sizeOf(count), fills[toneOf(count, fullest)])}>{count > 0 ? whole(count) : ''}</span>
                </span>
              );
            })}
          </div>
          <span className="@max-[57rem]:hidden" />
        </div>
      )}
    </div>
  );
}
