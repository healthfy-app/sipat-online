import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from '@/components/ui/tooltip';
import { cn } from '@/lib/utils';
import { monthLabel, shortMonth } from './calendarWords';
import { monthsFrom } from './months';

/**
 * The twelve months of a year in one line, each with a bar as tall as the companies in training in it: where the year is
 * full is seen before any month is opened, and a click opens it. The mark of the month on the screen is one piece, which
 * slides from month to month of a year, under the months; in another year it is another mark, already in its place. The number of each month is written where there is room for it; where there is not, the
 * pointer over the month says it.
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
  const months = monthsFrom(`${year}-01`, 12);
  return (
    <TooltipProvider>
      <nav aria-label={`Meses de ${year}`} className="grid grid-cols-12 gap-(--gap) rounded-[1.25rem] border border-edge bg-card p-1.5 [--gap:0.125rem] [--tall:1.75rem] sm:p-2 sm:[--gap:0.25rem] short:[--tall:1.125rem]">
        <span aria-hidden="true" className="col-start-1 row-start-1 rounded-xl bg-muted transition-transform duration-300 ease-out" key={year}
          style={{ transform: `translateX(calc(${months.indexOf(month)} * (100% + var(--gap))))` }} />
        {months.map((own, index) => {
          const count = counts?.[index] ?? 0;
          const said = count > 0 && !alone ? `${monthLabel(own)}: ${count === 1 ? '1 empresa' : `${count} empresas`}` : null;
          const bar = (
            <button
              aria-current={own === month ? 'true' : undefined}
              aria-label={said ?? monthLabel(own)}
              className={cn(
                'relative row-start-1 m-0 grid h-[4.25rem] min-w-0 cursor-pointer content-end justify-items-center gap-1 rounded-xl border-0 bg-transparent px-0 pb-1.5 transition-colors duration-150 short:h-14',
                'focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring',
                own !== month && 'hover:bg-muted/60',
              )}
              key={own}
              onClick={() => onMonth(own)}
              style={{ gridColumn: index + 1 }}
              type="button"
            >
              <span aria-hidden="true" className={cn('block w-[min(1.5rem,62%)] rounded-t-[4px] rounded-b-[1px] transition-[height,background-color] duration-300 ease-out', own === month ? 'bg-primary' : 'bg-primary/40')}
                style={{ height: count > 0 ? `max(3px, calc(var(--tall) * ${(count / most).toFixed(3)}))` : 0 }} />
              <span aria-hidden="true" className="flex items-baseline gap-1 text-[0.625rem] leading-none sm:text-xs">
                <span className={cn(own === month ? 'font-bold text-forest' : 'font-medium text-ink-soft')}>{shortMonth(own)}</span>
                {said && <span className="tabular-nums text-muted-foreground max-lg:hidden">{count}</span>}
              </span>
            </button>
          );
          // the number is on the screen from `lg` up: under that, the pointer over the month says it
          return said ? <Tooltip key={own}><TooltipTrigger asChild>{bar}</TooltipTrigger><TooltipContent className="first-letter:uppercase lg:hidden">{said}</TooltipContent></Tooltip> : bar;
        })}
      </nav>
    </TooltipProvider>
  );
}
