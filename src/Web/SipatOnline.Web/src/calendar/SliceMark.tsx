import { memo, type CSSProperties } from 'react';
import { cn } from '@/lib/utils';
import type { Slice } from './calendarModel';
import type { Density } from './calendarView';
import { shortDay } from './calendarWords';

/** How tall a line is: with the name written on it when the month is alone, a dash when there are many. */
export const lineHeight: Record<Density, string> = { roomy: 'h-[22px]', cozy: 'h-[7px]', compact: 'h-[5px]' };

/** The ends of a training are rounded and stand a little apart from the neighbour; where it only goes on, the line is cut straight. */
const startCap: Record<Density, string> = { roomy: 'left-0.5 rounded-l-[5px]', cozy: 'left-0.5 rounded-l-full', compact: 'left-0.5 rounded-l-full' };
const endCap: Record<Density, string> = { roomy: 'right-0.5 rounded-r-[5px]', cozy: 'right-0.5 rounded-r-full', compact: 'right-0.5 rounded-r-full' };

/** A training that is out is filled; a draft is only outlined, as what is still a plan. */
function fillOf(slice: Slice): string {
  const strong = slice.kind === 'day';
  if (slice.entry.training.isOut) return strong ? 'bg-(--company)' : 'bg-(--company-wash)';
  return cn('border-y border-(--company)', strong ? 'bg-(--company-wash)' : 'bg-card', slice.starts && 'border-l', slice.ends && 'border-r');
}

/**
 * The name over the line, written once for the whole stretch of the week. Each day holds a copy of it, moved back to
 * where the stretch starts and cut at the day's own edges, so the letters change colour exactly where the paint under
 * them changes. Where there is room it also says until when the company is open, which the line itself does not show.
 */
function LineName({ slice }: { slice: Slice }) {
  const { entry, kind, at, span } = slice;
  const overFill = kind === 'day' && entry.training.isOut;
  return (
    <span
      className={cn(
        'pointer-events-none absolute inset-y-0 left-[calc(var(--day-at)*-100%)] w-[calc(var(--day-span)*100%)] truncate px-2 text-left text-[0.6875rem] leading-[22px]',
        overFill ? 'text-(--company-ink)' : 'text-foreground',
      )}
      style={{ ['--day-at' as string]: at, ['--day-span' as string]: span }}
    >
      <b className="font-bold" data-no-translate>{entry.company.name}</b>
      <span className="font-medium opacity-85" data-no-translate> {entry.training.title}</span>
      {entry.until > entry.training.lastDay && <span className="opacity-70"> · {`aberta até ${shortDay(entry.until)}`}</span>}
    </span>
  );
}

/**
 * One training on one of its days. The days of a training stand side by side with nothing between them, so the eye reads
 * one line: strong on a day with a date, light while the training is only open.
 */
export const SliceMark = memo(function SliceMark({ slice, density, paint, dimmed }: {
  slice: Slice; density: Density; paint: CSSProperties | undefined; dimmed: boolean;
}) {
  return (
    <span
      className={cn('relative block overflow-hidden transition-opacity duration-200', lineHeight[density], dimmed && 'opacity-20')}
      data-company={slice.entry.company.id}
      style={paint}
    >
      <span className={cn('absolute inset-0', fillOf(slice), slice.starts && startCap[density], slice.ends && endCap[density])} />
      {density === 'roomy' && <LineName slice={slice} />}
    </span>
  );
});
