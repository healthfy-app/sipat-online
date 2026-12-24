import type { ComponentProps } from 'react';
import { cn } from '@/lib/utils';

/*
 * The header of an operations page, in the language of the participant's screen: one white box and, as far as the width
 * allows, one line with the title, the numbers and the main action.
 */

export function Hero({ className, ...props }: ComponentProps<'header'>) {
  return <header className={cn('flex flex-wrap items-center justify-between gap-x-6 gap-y-3 rounded-[1.25rem] border border-edge bg-white px-5 py-[0.9rem] text-forest motion-safe:[&[data-slot]]:animate-ops-rise', className)} data-slot="page-header" {...props} />;
}

export function HeroCopy({ className, ...props }: ComponentProps<'div'>) {
  return <div className={cn('flex min-w-0 flex-auto flex-wrap items-center gap-x-6 gap-y-[0.35rem]', className)} {...props} />;
}

/** Above the title, kept out of sight. */
export const heroEyebrow = 'hidden';

export const heroTitle = 'm-0 text-[clamp(1.375rem,2.2vw,1.75rem)] font-extrabold leading-[1.15] tracking-[-0.03em] text-forest wrap-anywhere';

/** The sentence repeats the numbers beside it: it stays for screen readers, and `keep` shows it where it explains something. */
export function HeroLead({ className, keep = false, ...props }: ComponentProps<'p'> & { keep?: boolean }) {
  return <p className={cn(keep ? 'm-0 flex-[0_0_100%] text-[0.8125rem] text-ink-soft' : 'absolute size-px overflow-hidden whitespace-nowrap [clip:rect(0_0_0_0)]', className)} {...props} />;
}

/** The numbers, one `li` each, with the figure in a `strong`. */
export function HeroStats({ className, ...props }: ComponentProps<'ul'>) {
  return <ul className={cn(
    'm-0 flex list-none flex-wrap gap-x-5 gap-y-1 p-0 text-[0.8125rem] text-ink-soft',
    '[&_li]:inline-flex [&_li]:items-center [&_li]:gap-[0.35rem] [&_svg]:size-4 [&_svg]:text-action',
    '[&_strong]:text-[0.9375rem] [&_strong]:font-extrabold [&_strong]:tabular-nums [&_strong]:text-forest',
    className,
  )} {...props} />;
}

export function HeroToolbar({ className, ...props }: ComponentProps<'div'>) {
  return <div className={cn('flex flex-wrap justify-end gap-2 max-[641px]:w-full max-[641px]:justify-stretch max-[641px]:*:flex-auto', className)} {...props} />;
}

/* The buttons of a hero are pills. These go on a `Button`, over its variant. */
const pill = 'rounded-full focus-visible:outline-3 focus-visible:outline-offset-2 focus-visible:outline-[color-mix(in_srgb,var(--color-primary)_45%,transparent)] hover:not-disabled:border-forest';

export const heroAction = cn(pill, 'border-edge-strong bg-white text-forest hover:border-edge-strong hover:bg-white hover:text-forest');
/**
 * The main action. `--color-primary` is read by name, as it was: that variable is resolved at the root, so it stays the
 * system's green whatever the company's brand colour is.
 */
export const heroActionPrimary = cn(pill, 'border-(--color-primary) bg-(--color-primary) px-5 font-extrabold text-primary-foreground hover:border-(--color-primary) hover:bg-(--color-primary) hover:not-disabled:bg-[color-mix(in_srgb,var(--color-primary)_88%,black)] hover:text-primary-foreground');
/** An action that stands out from the white ones without being the main one: soft green. */
export const heroActionTonal = cn(pill, 'border-primary/35 bg-primary/10 font-bold text-primary hover:border-primary/35 hover:bg-primary/10 hover:text-primary');
