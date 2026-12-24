import { cn } from '@/lib/utils';
import { dayRing } from './dayStyles';

// the rows come one after the other: `--i` is the place of each
export const row = 'motion-safe:animate-day-item motion-safe:[animation-delay:calc(200ms+var(--i,0)*45ms)]';
export const item = cn('grid min-h-[3.75rem] w-full cursor-pointer grid-cols-[auto_minmax(0,1fr)] items-center gap-3 rounded-[14px] border border-solid px-3 py-[0.6rem] text-left text-forest transition-[background-color,border-color] duration-160 ease-[ease] disabled:cursor-progress', dayRing);
export const currentItem = 'border-forest bg-paper';
export const otherItem = 'border-transparent bg-transparent not-disabled:hover:bg-paper';
export const mark = 'grid size-9 place-items-center rounded-full bg-edge-mid text-[0.9375rem] font-extrabold text-forest tabular-nums transition-[background-color,color] duration-250 ease-[ease]';
export const doneMark = 'bg-action text-white';
export const checked = 'motion-safe:animate-day-check';
export const checkIcon = cn('size-[1.1rem] stroke-3', checked);
export const copy = 'grid min-w-0 gap-[0.15rem]';
export const itemTitle = 'text-[0.9375rem] leading-[1.3] font-bold wrap-anywhere';
export const meta = 'flex flex-wrap gap-[0.35rem] text-[0.8125rem] font-semibold text-ink-soft tabular-nums';

/** What a row of the list is, before its small text: a play for a video, a gamepad for a game, whatever its state. */
export const kindMark = 'size-3.5 shrink-0 self-center';
