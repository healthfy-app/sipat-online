import type { Variants } from 'motion/react';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';

/** The buttons of the stage: the golden one is the way forward, the quiet one is everything else. */
export const stageButton = {
  gold: cn('m-0 inline-flex min-h-12 cursor-pointer items-center justify-center gap-2 rounded-full border-0 bg-signal px-6 font-display text-base font-bold text-forest-deep',
    'shadow-[0_14px_30px_-14px_--alpha(var(--color-signal)/70%)] transition-[translate,scale,filter] duration-150 ease-out hover:-translate-y-0.5 hover:brightness-105',
    'active:translate-y-0 active:scale-[0.97] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white'),
  quiet: cn('m-0 inline-flex min-h-12 cursor-pointer items-center justify-center gap-2 rounded-full border border-solid border-white/25 bg-transparent px-5 font-display text-base font-semibold text-white',
    'transition-[background-color,scale] duration-150 ease-out hover:bg-white/10 active:scale-[0.97] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal'),
};

/**
 * The foot of a board: what the last move was worth and the way forward. It rests at the bottom of the frame, where the
 * thumb is, and in the same place for every question; on a phone the button is as wide as the screen.
 */
export const boardFoot = 'mt-auto grid gap-3 @lg:flex @lg:flex-wrap @lg:items-center @lg:justify-between';
export const footButton = 'w-full scroll-mb-4 @lg:w-auto';

export const rise: Variants = {
  hidden: { opacity: 0, y: 14 },
  shown: { opacity: 1, y: 0, transition: { duration: 0.45, ease: easeOut } },
};
export const pop: Variants = {
  hidden: { opacity: 0, scale: 0.6 },
  shown: { opacity: 1, scale: 1, transition: { type: 'spring', stiffness: 360, damping: 18 } },
};
