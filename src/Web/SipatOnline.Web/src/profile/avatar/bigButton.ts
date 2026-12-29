import { cn } from '@/lib/utils';

/** The buttons of the avatar page: tall enough for any finger, and each with the word of what it does. */
export const bigButton = (quiet = false) => cn(
  'm-0 inline-flex min-h-13 cursor-pointer items-center justify-center gap-2.5 rounded-full border-0 px-6 font-display text-[1.0625rem] font-bold no-underline transition-[transform,opacity,background-color] duration-150 active:scale-[0.97]',
  'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint) disabled:cursor-default disabled:opacity-50 disabled:active:scale-100',
  quiet ? 'bg-white/14 text-white ring-1 ring-white/20 ring-inset hover:bg-white/24' : 'bg-white text-(--rank-ink) shadow-[0_10px_24px_-12px_rgb(0_0_0/70%)]',
);
