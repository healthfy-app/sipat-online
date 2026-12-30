import { ArrowRight } from 'lucide-react';
import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';
import { dayIn, monthBarsOf, untilOf, type Period } from './periodModel';
import { PeriodTrack } from './PeriodTrack';
import { timelineColumns } from './TimelineHead';

/**
 * A line of the timeline: who it is of, its period along the days of the month and, at the end, until when it goes; an
 * arrow says that day is after the month. Where the days have no room beside the name (see `timelineColumns`), the
 * period is under it, as wide as the timeline. A name of two lines makes its line taller.
 *
 * The period is only drawn, so the line also says it in words: to the pointer that stops over it, and to who does not
 * see it, in the place of the date at its end.
 */
export function TimelineRow({ lead, period, month, days, draft, said }: {
  lead: ReactNode; period: Period; month: string;
  /** How many days the month has. */
  days: number;
  /** Nobody has it yet. */
  draft: boolean;
  /** The line in words. */
  said: string;
}) {
  const until = untilOf(period, month);
  return (
    <li
      className={cn(timelineColumns, 'relative min-h-9 py-1 transition-colors duration-150 hover:bg-muted/70 @max-[57rem]:grid-cols-[minmax(0,1fr)_auto] @max-[57rem]:gap-y-1.5 @max-[57rem]:py-2')}
      title={said}
    >
      <div className="flex min-w-0 items-center">{lead}</div>
      <div className="@max-[57rem]:col-span-2 @max-[57rem]:row-start-2"><PeriodTrack bars={monthBarsOf(period, month)} days={days} draft={draft} /></div>
      <span aria-hidden="true" className="flex items-center justify-end gap-1 text-xs whitespace-nowrap tabular-nums text-muted-foreground @max-[57rem]:col-start-2 @max-[57rem]:row-start-1">
        {until && <span>{`até ${dayIn(until.day, month)}`}</span>}
        {until?.later && <ArrowRight className="size-3" />}
      </span>
      <span className="sr-only">{said}</span>
    </li>
  );
}
