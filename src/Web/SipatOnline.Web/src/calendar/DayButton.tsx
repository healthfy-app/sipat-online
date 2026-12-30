import { memo } from 'react';
import { whole } from '@/lib/format';
import { cn } from '@/lib/utils';
import type { Mark, Tone } from './calendarModel';
import { isLow, type Density } from './MonthLines';
import { weekdayAndDay } from './calendarWords';

/** The greens of a day, from nobody to the fullest. */
const tones: Record<Tone, string> = { 0: 'hover:bg-muted', 1: 'bg-primary/10 hover:bg-primary/16', 2: 'bg-primary/22 hover:bg-primary/28', 3: 'bg-primary/36 hover:bg-primary/42', 4: 'bg-primary/52 hover:bg-primary/58' };

/** A day of a company alone: strong when it has training; light while a training is open, and after it until the company closes. */
const light = 'bg-primary/14 hover:bg-primary/20';
const marked = { held: 'bg-primary text-primary-foreground', open: light, kept: light } as const;

/** The day that is chosen, in a month that draws lines: they cross it, so it is a light ground with a thin line around, not a strong ring. */
const chosenUnderLines = 'bg-primary/7 ring-[1.5px] ring-forest/55';

/** The size of the count follows the room the day has: a hundred companies, or a thousand, still fit the narrow day of a phone. */
function sizeOf(count: number): string {
  if (count > 999) return 'text-lg @max-[5rem]:text-sm @max-[3.5rem]:text-xs';
  return count > 99 ? 'text-xl @max-[5rem]:text-base @max-[3.5rem]:text-sm' : 'text-xl @max-[3.5rem]:text-lg';
}

/** The ground of a day: what it is to the company alone on the calendar, nothing under the lines of a month, or the green of its count. */
function groundOf(alone: boolean, kind: Mark['kind'], lined: Density | null, tone: Tone): string {
  if (alone) return kind ? marked[kind] : 'hover:bg-muted';
  return lined ? 'hover:bg-muted' : tones[tone];
}

/** What is around a day: the mark of the one that is chosen, or the light line of a day with nothing on it. */
const aroundOf = (isChosen: boolean, lined: Density | null, empty: boolean): string | false =>
  (isChosen ? (lined ? chosenUnderLines : 'ring-2 ring-forest') : empty && !lined && 'ring-1 ring-edge/70');

/** What the day says to who cannot see it. */
function dayLabel(day: string, count: number, mark: Mark | null): string {
  const said = mark
    ? [mark.kind === 'held' && 'Dia de treinamento', mark.kind === 'open' && 'Treinamento aberto', mark.kind === 'kept' && 'Empresa aberta', mark.closes && 'Último dia aberto da empresa'].filter(Boolean).join(', ')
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
 *
 * `lined`: the month draws a line for each company under the dates, and the day itself is only its date, with nothing
 * around it: the weeks are ruled apart instead (see `MonthGrid`). Who is in training on it is still said to who does not
 * see it. Where the weeks are low the date is smaller and at the very top, out of the way of the lines.
 */
export const DayButton = memo(function DayButton({ day, count, tone, isToday, isChosen, tabbable, kind, closes, alone, lined, onOpen }: {
  day: string; count: number; tone: Tone; isToday: boolean; isChosen: boolean; tabbable: boolean;
  /** A company is alone on the calendar, and `kind` and `closes` are its own. */
  alone: boolean; kind: Mark['kind']; closes: boolean;
  lined: Density | null;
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
        groundOf(alone, kind, lined, tone),
        'ring-inset', aroundOf(isChosen, lined, empty),
      )}
      data-day={day}
      onClick={() => onOpen(day)}
      tabIndex={tabbable ? 0 : -1}
      type="button"
    >
      <span className={cn(
        'absolute grid place-items-center rounded-full font-medium tabular-nums',
        lined && isLow(lined) ? 'top-px left-0.5 h-3.5 min-w-3.5 text-[0.6875rem] leading-none' : 'top-[min(var(--pad),calc((100%-1.25rem)/2))] left-(--pad) h-5 min-w-5 text-xs',
        isToday ? 'bg-forest px-1 font-bold text-white' : empty && 'text-muted-foreground',
      )}>{Number(day.slice(8))}</span>
      {!alone && !lined && count > 0 && <span className={cn(sizeOf(count), 'absolute right-(--pad) bottom-[min(var(--pad),calc((100%-1lh)/2))] leading-none font-bold tabular-nums tracking-[-0.02em]')}>{whole(count)}</span>}
      {alone && closes && <span aria-hidden="true" className="absolute right-(--pad) bottom-[min(var(--pad),calc((100%-0.625rem)/2))] size-2.5 rounded-full border-2 border-current" />}
    </button>
  );
});
