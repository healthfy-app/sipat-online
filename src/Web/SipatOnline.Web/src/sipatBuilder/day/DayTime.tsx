import type { CSSProperties } from 'react';
import { extrasSuffix } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import { columnArrival, filled, phoneCell } from '@/sipatBuilder/board/boardCells';
import { dayDuration, dayVideoCounts, formatClock, type Catalog, type DaySlots } from '@/sipatBuilder/model';

/** The foot of a day's column: how long it takes and how many videos it has. */
export default function DayTime({ day, index, catalog }: { day: DaySlots; index: number; catalog: Catalog }) {
  const counts = dayVideoCounts(filled(day.videos), catalog);
  return <div className={cn(columnArrival, 'flex items-baseline justify-between gap-2 border-r border-border bg-muted px-4 py-3 short:py-0.5', phoneCell, 'max-[760px]:grid max-[760px]:grid-cols-[minmax(0,1fr)_auto] max-[760px]:items-center max-[760px]:gap-x-3 max-[760px]:gap-y-0 max-[760px]:border max-[760px]:rounded-b-2xl max-[760px]:pt-2.5 max-[760px]:pb-3')} data-part="time" style={{ '--i': index, '--order': index * 3 + 2, gridColumn: index + 1, gridRow: 3 } as CSSProperties}>
    <span aria-hidden="true" className="hidden text-[0.6875rem] font-bold tracking-[0.06em] text-muted-foreground uppercase max-[760px]:col-start-1 max-[760px]:block">Tempo total</span>
    <span className="text-xl font-extrabold short:text-base tabular-nums text-foreground max-[760px]:col-start-1 max-[760px]:text-[1.375rem] max-[760px]:leading-tight">{formatClock(dayDuration(day, catalog))}</span>
    <span className="text-xs text-muted-foreground max-[760px]:col-start-2 max-[760px]:row-span-2 max-[760px]:row-start-1 max-[760px]:text-sm">{`${counts.house} ${counts.house === 1 ? 'vídeo' : 'vídeos'}${extrasSuffix(counts.extras)}`}</span>
  </div>;
}
