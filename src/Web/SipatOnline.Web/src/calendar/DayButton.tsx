import { memo, type CSSProperties } from 'react';
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip';
import { plural } from '@/lib/format';
import { cn } from '@/lib/utils';
import type { DayCell } from './calendarModel';
import type { Density } from './calendarView';
import { weekdayAndDay } from './calendarWords';
import { DayTip } from './DayTip';
import { lineHeight, SliceMark } from './SliceMark';

const numberRow: Record<Density, string> = { roomy: 'h-8 justify-start px-1.5', cozy: 'h-7 justify-center', compact: 'h-6 justify-center' };
const numberMark: Record<Density, string> = {
  roomy: 'size-6 text-[0.8125rem]',
  cozy: 'size-[22px] text-xs',
  compact: 'size-5 text-[0.6875rem]',
};
const lines: Record<Density, string> = { roomy: 'gap-[3px] pb-1.5', cozy: 'gap-[3px] pb-1.5', compact: 'gap-0.5 pb-1' };
const moreRow: Record<Density, string> = {
  roomy: 'h-3.5 px-2 text-left text-[0.625rem]',
  cozy: 'h-3 text-center text-[0.5625rem]',
  compact: 'h-2.5 text-center text-[0.5rem]',
};
/** The rings of the companies that close on the day, right after the number: as many as fit beside it. */
const rings: Record<Density, string> = { roomy: 'left-[2.125rem] gap-0.5', cozy: 'right-1 gap-px', compact: 'right-0.5 gap-px' };
const ring: Record<Density, string> = { roomy: 'size-[9px] border-2', cozy: 'size-[7px] border-[1.5px]', compact: 'size-[5px] border' };
const mostRings: Record<Density, number> = { roomy: 4, cozy: 2, compact: 2 };

/** Where a day is in the stretch a company stays open after its training: the band through the numbers is cut by it. */
export type Band = 'start' | 'in' | 'end' | 'only';

/** What the day says to who cannot see it: its trainings, and the companies that are only open on it. */
function dayLabel(cell: DayCell, onLines: number): string {
  const said = [
    onLines > 0 && plural(onLines, 'treinamento', 'treinamentos'),
    cell.stillOpen > 0 && plural(cell.stillOpen, 'empresa ainda aberta', 'empresas ainda abertas'),
  ].filter(Boolean);
  return said.length > 0 ? `${weekdayAndDay(cell.day)}: ${said.join(', ')}` : weekdayAndDay(cell.day);
}

/**
 * A day of a month: its number and, under it, a line for each training that is on it. A day with something on it opens
 * what that is, and says it before to who stops on it; an empty day is only a place the arrows pass by.
 *
 * `when`: the day is today, or went by already. `tabbable`: the one day the Tab key stops at, from which the arrows go to
 * the others. `lit`: the company the pointer is on, while the others fade. `band`: the day is among those that company
 * stays open after its training, painted behind the number with `bandPaint`. `hasMore`: some day of these months has more
 * trainings than lines, so every day keeps the place where that is said.
 */
export const DayButton = memo(function DayButton({ cell, density, when, tabbable, lit, band, bandPaint, hasMore, paints, onOpen }: {
  cell: DayCell; density: Density; when: 'past' | 'today' | 'coming'; tabbable: boolean; lit: string | null;
  band: Band | undefined; bandPaint: CSSProperties | undefined; hasMore: boolean;
  paints: ReadonlyMap<string, CSSProperties>; onOpen: (day: string) => void;
}) {
  const onLines = cell.slots.filter(Boolean).length + cell.rest.length;
  const hasAny = onLines + cell.closing.length + cell.stillOpen > 0;
  const date = Number(cell.day.slice(8));
  const button = (
    <button
      aria-disabled={!hasAny || undefined}
      aria-label={dayLabel(cell, onLines)}
      className={cn(
        'm-0 grid min-h-0 w-full content-start rounded-md border-0 bg-transparent p-0 text-foreground outline-none transition-colors duration-150',
        'focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring',
        hasAny ? 'cursor-pointer hover:bg-muted/70' : 'cursor-default',
      )}
      data-day={cell.day}
      onClick={() => { if (hasAny) onOpen(cell.day); }}
      tabIndex={tabbable ? 0 : -1}
      type="button"
    >
      <span className={cn('relative flex items-center', numberRow[density])}>
        {band && <span aria-hidden="true" className={cn(
          'absolute inset-y-[3px] bg-(--company-wash)',
          band === 'start' || band === 'only' ? 'left-1 rounded-l-full' : 'left-0',
          band === 'end' || band === 'only' ? 'right-1 rounded-r-full' : 'right-0',
        )} style={bandPaint} />}
        <span className={cn(
          'relative grid place-items-center rounded-full font-medium tabular-nums',
          numberMark[density],
          when === 'today' && 'bg-primary font-bold text-primary-foreground',
          when === 'past' && 'text-muted-foreground',
        )}>{date}</span>
        {cell.closing.length > 0 && <span aria-hidden="true" className={cn('absolute top-1/2 flex -translate-y-1/2', rings[density])}>
          {cell.closing.slice(0, mostRings[density]).map(entry => (
            <span
              className={cn('block rounded-full border-(--company) bg-card transition-opacity duration-200', ring[density], lit !== null && lit !== entry.company.id && 'opacity-20')}
              data-company={entry.company.id}
              key={entry.training.id}
              style={paints.get(entry.company.id)}
            />
          ))}
        </span>}
      </span>
      <span aria-hidden="true" className={cn('grid', lines[density])}>
        {cell.slots.map((slice, line) => (slice
          ? <SliceMark density={density} dimmed={lit !== null && lit !== slice.entry.company.id} key={slice.entry.training.id}
            paint={paints.get(slice.entry.company.id)} slice={slice} />
          : <span className={lineHeight[density]} key={line} />))}
      </span>
      {hasMore && <span aria-hidden="true" className={cn('block font-semibold leading-none tabular-nums text-muted-foreground', moreRow[density])}>
        {cell.rest.length > 0 && `+${cell.rest.length}`}
      </span>}
    </button>
  );
  return (
    <div className="min-w-0" role="gridcell">
      {hasAny
        ? <Tooltip><TooltipTrigger asChild>{button}</TooltipTrigger><TooltipContent className="p-3"><DayTip cell={cell} paints={paints} /></TooltipContent></Tooltip>
        : button}
    </div>
  );
});
