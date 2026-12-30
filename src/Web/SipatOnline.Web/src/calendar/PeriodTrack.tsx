import { cn } from '@/lib/utils';
import type { MonthBar } from './periodModel';

/**
 * A period drawn along the days of a month: light from where it starts to where it ends, and strong on its days of
 * training, each apart from the next by a hair. An end that is of this month is round; one of another month is cut
 * straight, so the line is seen to go on. A draft, which nobody has yet, is drawn in outline.
 *
 * `days` is how many the month has: each is a column, the same ones the head of the timeline writes the days in.
 */
export function PeriodTrack({ bars, days, draft }: { bars: MonthBar[]; days: number; draft: boolean }) {
  return (
    <span aria-hidden="true" className="grid h-3" style={{ gridTemplateColumns: `repeat(${days}, minmax(0, 1fr))` }}>
      {bars.map(bar => (
        <span
          className={cn(
            'row-start-1 grid h-3 overflow-hidden',
            draft ? 'border-0 border-y border-dashed border-primary/55' : 'bg-primary/20',
            bar.starts && 'rounded-l-full', bar.ends && 'rounded-r-full',
            draft && bar.starts && 'border-l', draft && bar.ends && 'border-r',
          )}
          key={bar.from}
          style={{ gridColumn: `${bar.from} / ${bar.to + 1}`, gridTemplateColumns: `repeat(${bar.to - bar.from + 1}, minmax(0, 1fr))` }}
        >
          {bar.held.map(day => (
            <i className={cn('row-start-1 border-r border-card last:border-r-0', draft ? 'bg-primary/35' : 'bg-primary')} key={day} style={{ gridColumn: day - bar.from + 1 }} />
          ))}
        </span>
      ))}
    </span>
  );
}
