import { box } from '@/learning/box';
import { cn } from '@/lib/utils';

/** The red of the heart, for the icons: their line and their filling are attributes, not classes. */
export const heartRed = 'var(--color-heart)';

// the box and the type of "Vídeos do dia", 44 px to touch, text that is read at a glance
export const card = cn('grid gap-3', box);
export const pressable = 'm-0 inline-flex cursor-pointer items-center justify-center gap-2 border font-bold! transition-[background-color,border-color,color,transform] duration-150 ease-out active:not-disabled:scale-[0.97] disabled:cursor-default';
export const solid = cn(pressable, 'min-h-11 rounded-xl border-transparent bg-action px-5 text-[0.9375rem]! text-white shadow-[0_8px_18px_-12px_--alpha(var(--color-action)/80%)] hover:not-disabled:bg-action-deep disabled:opacity-40 disabled:shadow-none');
export const quiet = cn(pressable, 'min-h-11 rounded-xl border-border bg-card px-4 text-[0.9375rem]! text-foreground hover:not-disabled:border-foreground/40 disabled:opacity-60');
export const textual = cn(pressable, '-ml-2 min-h-10! rounded-lg border-transparent bg-transparent px-2 text-sm! text-muted-foreground hover:not-disabled:bg-secondary hover:not-disabled:text-foreground');

/** The circle beside a name: the size of the one beside each video of the day. */
export const mark = 'size-9 text-[0.8125rem] font-extrabold';
