import { useEffect, type CSSProperties } from 'react';
import { cn } from '@/lib/utils';
import { lineColors } from './lineColors';
import { mostLines, weekPiecesOf, type MonthLine } from './periodModel';

const hueOf = (line: MonthLine) => ({ '--hue': lineColors[line.hue] }) as CSSProperties;

/**
 * How the lines of a month are drawn, in pixels: what the date of the day takes over them, how thick a line is, the air
 * between two, and the least that is left under the last one. Tall weeks have the date as every month has it, with lines
 * that are `roomy` or `snug`; in low ones the date is small and at the very top of the day (`low`, see `DayButton`),
 * with lines that are `tight`, `slim` or, in the lowest window with a month of six weeks, a `hair`.
 */
const densities = {
  roomy: { over: 32, line: 6, gap: 3, foot: 6, low: false },
  snug: { over: 30, line: 4, gap: 2, foot: 4, low: false },
  tight: { over: 16, line: 4, gap: 2, foot: 3, low: true },
  slim: { over: 15, line: 3, gap: 1, foot: 1, low: true },
  hair: { over: 15, line: 2, gap: 1, foot: 0, low: true },
} as const;
export type Density = keyof typeof densities;

/** Whether the weeks are so low that the date of a day is small and at its very top, out of the way of the lines. */
export const isLow = (density: Density): boolean => densities[density].low;

/** How tall a week has to be for so many lines, one under the other, under the date of its days. */
const roomFor = (density: Density, lanes: number): number => {
  const { line, gap, foot, over } = densities[density];
  return over + lanes * line + Math.max(0, lanes - 1) * gap + foot;
};

/**
 * A week is tall when every line a month may have fits it under a date of the usual size. Only the height says which
 * dates the days have, never how many lines there are: a month that waits for its lines already has its dates in place.
 */
const tallFrom = roomFor('snug', mostLines);

/** The thickest way so many lines fit a week of this height; null when not even the thinnest does. */
export function densityFor(lanes: number, weekHeight: number): Density | null {
  const ways: Density[] = weekHeight + 0.5 >= tallFrom ? ['roomy', 'snug'] : ['tight', 'slim', 'hair'];
  return ways.find(density => weekHeight + 0.5 >= roomFor(density, lanes)) ?? null;
}

/**
 * The lines of the companies over a week of the month, right under the dates as in any calendar: light for as long as
 * the company is on the calendar, strong on its days of training. An end of the line is round; where the week or the
 * month cuts it, it is straight. The lines of a week are one under the other with no empty place between two, in the
 * order they have all month, and let the pointer through. A company with only drafts has its line in outline.
 *
 * `lit` is the company the pointer is on in the key under the month: the other lines step back.
 */
export function WeekLines({ lines, week, lit, density }: {
  lines: MonthLine[]; week: (string | null)[]; lit: string | null; density: Density;
}) {
  const { over, line: thick, gap } = densities[density];
  const pieces = lines.flatMap(line => weekPiecesOf(line.bars, week).map(piece => ({ line, piece })));
  if (pieces.length === 0) return null;
  const lanes = [...new Set(pieces.map(({ line }) => line.lane))].sort((one, other) => one - other);
  return (
    <div
      aria-hidden="true"
      className="pointer-events-none absolute inset-x-0 grid grid-cols-7 gap-x-1 sm:gap-x-1.5"
      style={{ top: over, rowGap: gap, gridTemplateRows: `repeat(${lanes.length}, ${thick}px)` }}
    >
      {pieces.map(({ line, piece }) => (
        <span
          className={cn(
            'grid grid-cols-subgrid overflow-hidden transition-opacity duration-150',
            line.period.isOut ? 'bg-(--hue)/35' : 'border-0 border-y border-dashed border-(--hue)',
            piece.starts && 'rounded-l-full', piece.ends && 'rounded-r-full',
            !line.period.isOut && piece.starts && 'border-l', !line.period.isOut && piece.ends && 'border-r',
            lit !== null && lit !== line.period.company.id && 'opacity-20',
          )}
          key={`${line.period.company.id} ${piece.from}`}
          style={{ ...hueOf(line), gridColumn: `${piece.from + 1} / ${piece.to + 2}`, gridRow: lanes.indexOf(line.lane) + 1 }}
        >
          {piece.held.map(run => (
            <i className={cn('row-start-1', line.period.isOut ? 'bg-(--hue)' : 'bg-(--hue)/55')} key={run.from} style={{ gridColumn: `${run.from - piece.from + 1} / ${run.to - piece.from + 2}` }} />
          ))}
        </span>
      ))}
    </div>
  );
}

/**
 * Whose each line of the month is: the companies, each with its colour. The pointer on one leaves its line alone in
 * sight, and a click leaves the company alone on the calendar. It is one line tall, as the key of the numbers is, so the
 * month is as tall with lines as with numbers: where there is no room for every name, they are cut. What strong and light
 * mean is written only where it fits beside every name whole (the timeline always says it): it is in a line that wraps,
 * after a first thing of no width, and out of sight when it has wrapped.
 *
 * A click takes the key away with the pointer still on the name, and nothing says the pointer left: the key says so
 * itself when it goes, so no line is still stepped back when the month has its lines again.
 */
export function LinesKey({ lines, onLit, onCompany }: {
  lines: MonthLine[];
  onLit: (company: string | null) => void;
  onCompany: (id: string) => void;
}) {
  useEffect(() => () => onLit(null), [onLit]);
  return (
    <div className="flex h-4 min-w-0 items-center text-xs leading-4 text-muted-foreground max-sm:h-auto">
      <ul aria-label="Empresas do mês" className="m-0 flex min-w-0 list-none items-center gap-x-3.5 p-0 max-sm:flex-wrap max-sm:gap-y-1.5">
        {lines.map(line => {
          const { id, name } = line.period.company;
          return (
            <li className="flex min-w-0" key={id}>
              <button
                className="relative m-0 flex min-h-0 min-w-0 cursor-pointer items-center gap-1.5 border-0 bg-transparent p-0 text-xs leading-4 font-medium text-ink-soft transition-colors duration-150 after:absolute after:-inset-x-1.5 after:-inset-y-2 hover:text-forest focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
                onBlur={() => onLit(null)}
                onClick={() => onCompany(id)}
                onFocus={() => onLit(id)}
                onPointerEnter={() => onLit(id)}
                onPointerLeave={() => onLit(null)}
                title={name}
                type="button"
              >
                <span aria-hidden="true" className={cn('h-1.5 w-3.5 shrink-0 rounded-full', line.period.isOut ? 'bg-(--hue)' : 'border border-dashed border-(--hue)')} style={hueOf(line)} />
                <span className="truncate" data-no-translate>{name}</span>
              </button>
            </li>
          );
        })}
      </ul>
      <div className="flex h-4 min-w-0 flex-1 flex-wrap justify-end overflow-hidden max-sm:hidden">
        <span aria-hidden="true" className="h-4 w-px" />
        <ul aria-label="Como ler o calendário" className="m-0 flex h-4 shrink-0 list-none items-center gap-x-3.5 p-0 pl-4">
          <li className="flex items-center gap-1.5"><span aria-hidden="true" className="h-1.5 w-3.5 rounded-full bg-foreground/60" />Dia de treinamento</li>
          <li className="flex items-center gap-1.5"><span aria-hidden="true" className="h-1.5 w-3.5 rounded-full bg-foreground/20" />Treinamento aberto</li>
        </ul>
      </div>
    </div>
  );
}
