import { memo } from 'react';
import { cn } from '@/lib/utils';
import type { Mark, Tone } from './calendarModel';
import { weekdayAndDay } from './calendarWords';

/** The greens of a day, from nobody to the fullest. */
const tones: Record<Tone, string> = { 0: 'hover:bg-muted', 1: 'bg-primary/10 hover:bg-primary/16', 2: 'bg-primary/22 hover:bg-primary/28', 3: 'bg-primary/36 hover:bg-primary/42', 4: 'bg-primary/52 hover:bg-primary/58' };

const marked = { held: 'bg-primary text-primary-foreground', open: 'bg-primary/14 hover:bg-primary/20' } as const;

/** What the day says to who cannot see it. */
function dayLabel(day: string, count: number, mark: Mark | null): string {
  const said = mark
    ? [mark.kind === 'held' && 'Dia de treinamento', mark.kind === 'open' && 'Treinamento aberto', mark.closes && 'Último dia aberto da empresa'].filter(Boolean).join(', ')
    : count > 0 && (count === 1 ? '1 empresa em treinamento' : `${count} empresas em treinamento`);
  return said ? `${weekdayAndDay(day)}: ${said}` : weekdayAndDay(day);
}

/**
 * A day of the month: its date and how many companies are in training on it, over a green that is stronger the more they
 * are; an empty day has only a light line around it. It is one mark however many companies there are; who they are is told beside the calendar when the day is chosen.
 *
 * With `mark` a company is alone on the calendar, and the day says what it is to that company instead. `tabbable`: the one
 * day the Tab key stops at, from which the arrows go to the others.
 */
export const DayButton = memo(function DayButton({ day, count, tone, isToday, isChosen, tabbable, kind, closes, alone, onOpen }: {
  day: string; count: number; tone: Tone; isToday: boolean; isChosen: boolean; tabbable: boolean;
  /** A company is alone on the calendar, and `kind` and `closes` are its own. */
  alone: boolean; kind: Mark['kind']; closes: boolean;
  onOpen: (day: string) => void;
}) {
  return (
    <button
      aria-label={dayLabel(day, count, alone ? { kind, closes } : null)}
      aria-pressed={isChosen}
      className={cn(
        'relative m-0 grid h-full w-full min-w-0 cursor-pointer content-between rounded-xl border-0 bg-transparent p-1.5 text-left text-foreground transition-colors duration-150 sm:p-2',
        'focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-ring',
        alone ? (kind ? marked[kind] : 'hover:bg-muted') : tones[tone],
        'ring-inset', isChosen ? 'ring-2 ring-forest' : !(alone ? kind : count) && 'ring-1 ring-edge/70',
      )}
      data-day={day}
      onClick={() => onOpen(day)}
      tabIndex={tabbable ? 0 : -1}
      type="button"
    >
      <span className={cn('grid h-5 min-w-5 place-items-center justify-self-start rounded-full text-xs font-medium tabular-nums', isToday && 'bg-forest px-1 font-bold text-white')}>{Number(day.slice(8))}</span>
      {!alone && count > 0 && <span className="justify-self-end text-lg leading-none font-bold tabular-nums tracking-[-0.02em] sm:text-xl">{count}</span>}
      {alone && closes && <span aria-hidden="true" className="size-2.5 justify-self-end rounded-full border-2 border-current" />}
    </button>
  );
});
