import { cn } from '@/lib/utils';
import { monthLabel, shortMonth } from './calendarWords';
import { monthsFrom } from './months';

/**
 * The twelve months of a year, each with a bar as tall as the companies in training in it: where the year is full is seen
 * before any month is opened, and a click opens it.
 */
export function YearStrip({ year, month, counts, alone, onMonth }: {
  year: string; month: string;
  /** The companies of each month; null while they have not come. */
  counts: number[] | null;
  /** The bars are of one company alone: they say in which months it is, and a number would always be 1. */
  alone: boolean;
  onMonth: (month: string) => void;
}) {
  const most = Math.max(1, ...(counts ?? []));
  return (
    <nav aria-label={`Meses de ${year}`} className="grid grid-cols-12 gap-1 rounded-[1.25rem] border border-edge bg-card p-2 max-sm:grid-cols-6">
      {monthsFrom(`${year}-01`, 12).map((own, index) => {
        const count = counts?.[index] ?? 0;
        return (
          <button
            aria-current={own === month ? 'true' : undefined}
            aria-label={count > 0 && !alone ? `${monthLabel(own)}: ${count === 1 ? '1 empresa' : `${count} empresas`}` : monthLabel(own)}
            className={cn(
              'm-0 grid h-[4.25rem] min-w-0 cursor-pointer content-end justify-items-center gap-1 rounded-xl border-0 px-1 pb-1.5 transition-colors duration-150',
              'focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring',
              own === month ? 'bg-muted' : 'bg-transparent hover:bg-muted/60',
            )}
            key={own}
            onClick={() => onMonth(own)}
            type="button"
          >
            <span aria-hidden="true" className={cn('block w-6 rounded-[3px] transition-[height] duration-300 ease-out', own === month ? 'bg-primary' : 'bg-primary/40')}
              style={{ height: count > 0 ? `${Math.max(3, Math.round(count / most * 28))}px` : 0 }} />
            <span aria-hidden="true" className="flex items-baseline gap-1 text-xs leading-none">
              <span className={cn(own === month ? 'font-bold text-forest' : 'font-medium text-ink-soft')}>{shortMonth(own)}</span>
              {count > 0 && !alone && <span className="tabular-nums text-muted-foreground max-lg:hidden">{count}</span>}
            </span>
          </button>
        );
      })}
    </nav>
  );
}
