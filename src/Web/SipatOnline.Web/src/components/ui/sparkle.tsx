import { cn } from '@/lib/utils';

/**
 * A small four-point star, for the moments worth a twinkle (a lit star, a first place). Decorative: it is placed and
 * sized by the classes it is given, and twinkles only where movement is welcome (`motion-safe:animate-twinkle`).
 */
export function Sparkle({ className }: { className?: string }) {
  return <svg aria-hidden="true" className={cn('pointer-events-none', className)} fill="currentColor" viewBox="0 0 24 24">
    <path d="M12 0c1 7 4 10 12 12-8 2-11 5-12 12-1-7-4-10-12-12 8-2 11-5 12-12z" />
  </svg>;
}
