import { memo } from 'react';
import { whole } from '@/lib/format';
import { cn } from '@/lib/utils';
import type { Mark, Tone } from './calendarModel';
import { weekdayAndDay } from './calendarWords';

/** The greens of a day, from nobody to the fullest. */
const tones: Record<Tone, string> = { 0: 'hover:bg-muted', 1: 'bg-primary/10 hover:bg-primary/16', 2: 'bg-primary/22 hover:bg-primary/28', 3: 'bg-primary/36 hover:bg-primary/42', 4: 'bg-primary/52 hover:bg-primary/58' };

const marked = { held: 'bg-primary text-primary-foreground', open: 'bg-primary/14 hover:bg-primary/20' } as const;

/** The size of the count follows the room the day has: a hundred companies, or a thousand, still fit the narrow day of a phone. */
function sizeOf(count: number): string {
  if (count > 999) return 'text-lg @max-[5rem]:text-sm @max-[3.5rem]:text-xs';
  return count > 99 ? 'text-xl @max-[5rem]:text-base @max-[3.5rem]:text-sm' : 'text-xl @max-[3.5rem]:text-lg';
}

/** What the day says to who cannot see it. */
function dayLabel(day: string, count: number, mark: Mark | null): string {
  const said = mark
    ? [mark.kind === 'held' && 'Dia de treinamento', mark.kind === 'open' && 'Treinamento aberto', mark.closes && 'Último dia aberto da empresa'].filter(Boolean).join(', ')
    : count > 0 && (count === 1 ? '1 empresa em treinamento' : `${count} empresas em treinamento`);
  return said ? `${weekdayAndDay(day)}: ${said}` : weekdayAndDay(day);
}

/**
 * A day of the month: its date in one corner and, in the opposite one, how many companies are in training on it, over a
 * green that is stronger the more they are; an empty day has only a light line around it, and its date is quieter. It is
 * one mark however many companies there are; who they are is told beside the calendar when the day is chosen. The day is
 * as tall as its week, whatever that is, and gives a little under the finger. In the lowest window a week is under 2rem:
 * there the date and the count, each no taller than its own line, meet in the middle of the day's height (`--pad` is how
 * far from the corners they stay when there is room).
 *
 * With `mark` a company is alone on the calendar, and the day says what it is to that company instead. `tabbable`: the one
 * day the Tab key stops at, from which the arrows go to the others. Its place is a container (`@container`), which the
 * size of the count asks.
 */
export const DayButton = memo(function DayButton({ day, count, tone, isToday, isChosen, tabbable, kind, closes, alone, onOpen }: {
  day: string; count: number; tone: Tone; isToday: boolean; isChosen: boolean; tabbable: boolean;
  /** A company is alone on the calendar, and `kind` and `closes` are its own. */
  alone: boolean; kind: Mark['kind']; closes: boolean;
  onOpen: (day: string) => void;
}) {
  const empty = alone ? kind === null : count === 0;
  return (
    <button
      aria-current={isToday ? 'date' : undefined}
      aria-label={dayLabel(day, count, alone ? { kind, closes } : null)}
      aria-pressed={isChosen}
      className={cn(
        'relative m-0 block h-full min-h-0 w-full min-w-0 cursor-pointer rounded-xl border-0 bg-transparent p-0 text-left text-foreground',
        '[--pad:0.375rem] @min-[3.5rem]:[--pad:0.5rem]',
        'transition-[background-color,box-shadow,scale] duration-150 ease-out motion-safe:active:scale-[0.97]',
        'focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-ring',
        alone ? (kind ? marked[kind] : 'hover:bg-muted') : tones[tone],
        'ring-inset', isChosen ? 'ring-2 ring-forest' : empty && 'ring-1 ring-edge/70',
      )}
      data-day={day}
      onClick={() => onOpen(day)}
      tabIndex={tabbable ? 0 : -1}
      type="button"
    >
      <span className={cn(
        'absolute top-[min(var(--pad),calc((100%-1.25rem)/2))] left-(--pad) grid h-5 min-w-5 place-items-center rounded-full text-xs font-medium tabular-nums',
        isToday ? 'bg-forest px-1 font-bold text-white' : empty && 'text-muted-foreground',
      )}>{Number(day.slice(8))}</span>
      {!alone && count > 0 && <span className={cn(sizeOf(count), 'absolute right-(--pad) bottom-[min(var(--pad),calc((100%-1lh)/2))] leading-none font-bold tabular-nums tracking-[-0.02em]')}>{whole(count)}</span>}
      {alone && closes && <span aria-hidden="true" className="absolute right-(--pad) bottom-[min(var(--pad),calc((100%-0.625rem)/2))] size-2.5 rounded-full border-2 border-current" />}
    </button>
  );
});
