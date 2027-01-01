import { motion, useReducedMotion } from 'motion/react';
import { useState } from 'react';
import { niceMax } from '@/dashboard/charts';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';
import { money, roundMoney } from './format';

/**
 * What a month may hold, in the order it stacks from the baseline, each with its own colour: a step of the platform's
 * green for what came in, amber for what is due and blue for what is only expected. The three were checked for colour
 * blindness side by side; the amber is light on white, so every chart here has a legend and a table beside it.
 */
export const series = {
  received: { name: 'Recebido', fill: 'bg-fern-435' },
  toReceive: { name: 'A receber', fill: 'bg-gold-221' },
  renewal: { name: 'Renovação prevista', fill: 'bg-ocean-408' },
} as const;

type SeriesKey = keyof typeof series;

export interface Column {
  key: string;
  /** Under the column. */
  label: string;
  /** Under the label, where the year turns: 2027 */
  under?: string;
  /** In the tooltip: the month in full. */
  title: string;
  /** The month we are in. */
  strong?: boolean;
  parts: { series: SeriesKey; value: number }[];
}

/** The names of the colours, a small square each, as the columns wear them. */
export function Legend({ keys }: { keys: SeriesKey[] }) {
  return <ul className="m-0 flex list-none flex-wrap gap-x-4 gap-y-1 p-0 text-xs text-muted-foreground">
    {keys.map(key => <li className="flex items-center gap-1.5" key={key}>
      <span aria-hidden="true" className={cn('size-2.5 rounded-[3px]', series[key].fill)} />{series[key].name}
    </li>)}
  </ul>;
}

/** A column in words, for who hears the page. */
const saidOf = ({ title, parts }: Column) => {
  const filled = parts.filter(part => part.value > 0);
  return [title, ...(filled.length > 0 ? filled.map(part => `${series[part.series].name} ${money(part.value)}`) : ['nada neste mês'])].join(' · ');
};

/**
 * Thin columns, one per month, each a stack of its parts on a quiet grid. The month under the pointer, or the one the
 * keyboard is on, shows every part and the sum, and `onOpen` shows what is in it. A screen reader hears each month and
 * reads the table beside the chart. With a `min-h` as its height, the plot grows with the chart.
 */
export function StackedColumns({ columns, ariaLabel, height = 'h-44', className, onOpen }: {
  columns: Column[]; ariaLabel: string; height?: string; className?: string; onOpen: (key: string) => void;
}) {
  const reduced = useReducedMotion();
  const [hover, setHover] = useState<number | null>(null);
  const sums = columns.map(column => column.parts.reduce((sum, part) => sum + part.value, 0));
  const top = niceMax(Math.max(1, ...sums));
  const shown = hover === null ? null : columns[hover];
  const filled = shown ? shown.parts.filter(part => part.value > 0) : [];
  // at the edges the tooltip opens inward, so it never leaves the card
  const side = hover === null ? '' : hover < 2 ? 'left-0' : hover > columns.length - 3 ? 'right-0' : '-translate-x-1/2';

  return <div className={cn('grid grid-cols-[auto_minmax(0,1fr)] grid-rows-[1fr_auto] gap-x-2', className)}>
    <div aria-hidden="true" className={cn('grid content-between text-right text-[0.6875rem] text-muted-foreground tabular-nums', height)}>
      {[top, top / 2, 0].map(tick => <span className="-my-1.5 leading-3" key={tick}>{tick === 0 ? '0' : roundMoney(tick)}</span>)}
    </div>
    <div className={cn('relative min-w-0', height)}>
      <div aria-hidden="true" className="pointer-events-none absolute inset-0 grid content-between">
        <span className="border-t border-border/70" /><span className="border-t border-border/70" /><span className="border-t border-border" />
      </div>
      <div aria-label={ariaLabel} className="absolute inset-0 flex items-end gap-1" role="group">
        {columns.map((column, index) => {
          const parts = column.parts.filter(part => part.value > 0);
          // an empty month still says what it is, so it is not a disabled button
          return <button aria-disabled={parts.length === 0} aria-label={saidOf(column)} key={column.key}
            className="group m-0 flex h-full min-w-0 flex-1 cursor-pointer items-end justify-center border-0 bg-transparent p-0 outline-none aria-disabled:cursor-default"
            onBlur={() => setHover(null)} onClick={() => { if (parts.length > 0) { setHover(null); onOpen(column.key); } }} onFocus={() => setHover(index)}
            onMouseEnter={() => setHover(index)} onMouseLeave={() => setHover(null)} type="button">
            <span className={cn('flex h-full w-full max-w-6 flex-col-reverse gap-0.5 rounded-t-[5px] transition-opacity duration-150 group-focus-visible:ring-2 group-focus-visible:ring-ring',
              hover !== null && hover !== index && 'opacity-50')}>
              {parts.map((part, position) => <motion.span animate={{ height: `${part.value / top * 100}%` }}
                className={cn('block min-h-[3px] w-full shrink', series[part.series].fill, position === parts.length - 1 && 'rounded-t-[4px]')}
                initial={reduced ? false : { height: 0 }} key={part.series}
                transition={{ duration: 0.6, delay: reduced ? 0 : Math.min(index * 0.03, 0.4), ease: easeOut }} />)}
            </span>
          </button>;
        })}
      </div>
      {shown && hover !== null && <div className={cn('pointer-events-none absolute -top-2 z-10 grid -translate-y-full gap-1 rounded-lg bg-forest-deep px-3 py-2 text-xs whitespace-nowrap text-white shadow-overlay', side)}
        role="tooltip" style={side === '-translate-x-1/2' ? { left: `${(hover + 0.5) / columns.length * 100}%` } : undefined}>
        <span className="font-medium text-white/70 first-letter:uppercase">{shown.title}</span>
        {filled.map(part => <span className="flex items-center gap-2" key={part.series}>
          <span className={cn('h-0.5 w-3 rounded-full', series[part.series].fill)} />
          <strong className="font-semibold tabular-nums">{money(part.value)}</strong>
          <span className="text-white/70">{series[part.series].name}</span>
        </span>)}
        {filled.length === 0 && <span className="text-white/70">Nada neste mês</span>}
        {filled.length > 1 && <span className="mt-0.5 border-t border-white/15 pt-1 text-white/70">
          Soma <strong className="font-semibold text-white tabular-nums">{money(sums[hover])}</strong>
        </span>}
      </div>}
    </div>
    <div aria-hidden="true" className="col-start-2 mt-1.5 flex gap-1 text-[0.6875rem] text-muted-foreground">
      {columns.map(column => <span className={cn('grid min-w-0 flex-1 justify-items-center whitespace-nowrap', column.strong && 'font-semibold text-foreground')} key={column.key}>
        {column.label}{column.under && <span className="font-normal text-muted-foreground/80">{column.under}</span>}
      </span>)}
    </div>
  </div>;
}
