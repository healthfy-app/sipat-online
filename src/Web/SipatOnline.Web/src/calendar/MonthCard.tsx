import { memo, type CSSProperties } from 'react';
import { cn } from '@/lib/utils';
import type { MonthSheet } from './calendarModel';
import type { Density } from './calendarView';
import { monthLabel, monthName, weekdays } from './calendarWords';
import { DayButton, type Band } from './DayButton';

const card: Record<Density, string> = { roomy: 'gap-3 px-5 pt-4 pb-3', cozy: 'gap-2.5 px-4 pt-3.5 pb-2.5', compact: 'gap-2 px-3.5 pt-3 pb-2' };
const title: Record<Density, string> = { roomy: 'text-xl', cozy: 'text-base', compact: 'text-[0.9375rem]' };
const head: Record<Density, string> = { roomy: 'justify-start px-3 text-[0.6875rem]', cozy: 'justify-center text-[0.625rem]', compact: 'justify-center text-[0.5625rem]' };
/**
 * The days are squares ruled apart by a line so light that it only shows where nothing is painted: it is drawn as a
 * shadow inside each day, under what the day holds, so a training crosses it without a cut.
 */
const week = 'grid grid-cols-7 border-t border-edge/80 *:not-first:shadow-[inset_1px_0_0_color-mix(in_srgb,var(--color-edge)_80%,transparent)]';

/** The days a company stays open after its training, to paint behind their numbers while the company is in focus. */
export interface OpenStretch { from: string; to: string; paint: CSSProperties | undefined }

function bandOf(day: string, stretch: OpenStretch | null): Band | undefined {
  if (!stretch || day < stretch.from || day > stretch.to) return undefined;
  if (stretch.from === stretch.to) return 'only';
  return day === stretch.from ? 'start' : day === stretch.to ? 'end' : 'in';
}

/**
 * A month: its name and its weeks, from Sunday to Saturday. The days of the months around it are left out, so a day is
 * drawn once however many months are on the screen.
 */
export const MonthCard = memo(function MonthCard({ sheet, density, today, cursor, lit, stretch, hasMore, paints, onOpen }: {
  sheet: MonthSheet; density: Density; today: string;
  /** The day the Tab key stops at, when it is of this month. */
  cursor: string | null;
  lit: string | null; stretch: OpenStretch | null; hasMore: boolean; paints: ReadonlyMap<string, CSSProperties>; onOpen: (day: string) => void;
}) {
  return (
    <section className={cn('grid min-w-0 content-start rounded-[1.25rem] border border-edge bg-card', card[density])}>
      <h2 className={cn('m-0 flex min-w-0 items-baseline gap-1.5 font-extrabold leading-tight tracking-[-0.02em] text-forest', title[density])}>
        <span className="first-letter:uppercase">{monthName(sheet.month)}</span>
        <span className="font-medium tabular-nums text-ink-soft/60">{sheet.month.slice(0, 4)}</span>
      </h2>
      <div aria-label={monthLabel(sheet.month)} className="grid" role="grid">
        <div className="grid grid-cols-7 pb-1" role="row">
          {weekdays.map(weekday => (
            <span aria-label={weekday.long} className={cn('flex font-semibold uppercase tracking-[0.06em] text-ink-soft/55', head[density])} key={weekday.long} role="columnheader">
              <span aria-hidden="true">{weekday.short}</span>
            </span>
          ))}
        </div>
        {sheet.weeks.map((days, index) => (
          <div className={week} key={index} role="row">
            {days.map((cell, weekday) => (cell
              ? <DayButton band={bandOf(cell.day, stretch)} bandPaint={stretch?.paint} cell={cell} density={density} hasMore={hasMore} key={cell.day} lit={lit}
                onOpen={onOpen} paints={paints} tabbable={cell.day === cursor} when={cell.day === today ? 'today' : cell.day < today ? 'past' : 'coming'} />
              : <span key={weekday} role="gridcell" />))}
          </div>
        ))}
      </div>
    </section>
  );
});
