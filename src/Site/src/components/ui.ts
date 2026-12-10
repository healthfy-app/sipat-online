import { cn } from '../lib/cn';

/**
 * The class lists the screens share. A button answers the press at once (it shrinks a little), and its focus ring
 * shows only for the keyboard.
 */
const pressable = 'inline-flex shrink-0 cursor-pointer select-none items-center justify-center whitespace-nowrap transition-[scale,background-color,border-color,color,filter] duration-150 ease-out active:scale-[0.97] focus-visible:outline-2 focus-visible:outline-offset-2 disabled:pointer-events-none disabled:opacity-60';

const kinds = {
  signal: 'bg-signal font-bold text-forest-900 hover:brightness-[1.05] focus-visible:outline-signal-deep',
  dark: 'bg-forest-900 font-bold text-white hover:bg-forest-800 focus-visible:outline-forest-900 dark:bg-mint-300 dark:text-forest-950 dark:hover:bg-mint-300 dark:hover:brightness-110 dark:focus-visible:outline-mint-300',
  outline: 'border-[1.5px] border-ink bg-surface font-bold text-ink hover:bg-canvas focus-visible:outline-ink',
  outlineLight: 'border-[1.5px] border-white/45 font-bold text-white hover:border-white hover:bg-white/10 focus-visible:outline-white',
} as const;

const sizes = {
  md: 'h-12 gap-2 rounded-xl px-6 text-base',
  sm: 'h-10 gap-2 rounded-lg px-4 text-[15px]',
} as const;

export const button = (kind: keyof typeof kinds = 'signal', size: keyof typeof sizes = 'md', className?: string) =>
  cn(pressable, kinds[kind], sizes[size], className);

export const container = 'mx-auto w-full max-w-[1240px] px-5 sm:px-8';
/** The small label over a heading. No colour of its own: the site's classes are only joined, never merged, so each use picks its colour. */
export const eyebrow = 'flex items-center gap-3 text-sm font-semibold';
export const display = 'font-display text-[clamp(2rem,3.6vw,2.875rem)] font-bold leading-[1.08] tracking-[-0.03em] text-balance';
/** The line under a heading, with its colour chosen where it is used, as with eyebrow. */
export const lead = 'text-lg leading-relaxed text-pretty';

/** The heading of a checkout step. It takes the focus when the step changes, so it draws no outline. */
export const stepTitle = 'font-display text-[clamp(1.875rem,4vw,2.25rem)] font-extrabold leading-tight tracking-[-0.02em] outline-none';

/** A text field: the border turns green and a soft ring shows where the person is typing; red when it needs fixing. */
export const field = 'h-13 w-full min-w-0 rounded-[10px] border border-line-strong bg-surface px-3.5 text-base font-semibold text-ink outline-none transition-[border-color,box-shadow] duration-150 placeholder:font-medium placeholder:text-muted/70 focus:border-brand focus:ring-4 focus:ring-brand/15 aria-[invalid=true]:border-danger aria-[invalid=true]:focus:ring-danger/15';

/** A number field without the browser's arrows, which are too small to hit on a phone. */
export const numberField = '[appearance:textfield] [&::-webkit-inner-spin-button]:appearance-none [&::-webkit-outer-spin-button]:appearance-none';

export const errorText = 'text-sm font-semibold text-danger motion-safe:animate-caption';
