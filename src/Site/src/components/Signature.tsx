import { cn } from '../lib/cn';

/**
 * The platform's line: green for most of it and the yellow of a safety sign at the end, as the top of every screen of the
 * SIPAT Online draws it. On the site it opens the page and marks the small titles, so the site and the product read as
 * one thing. `onDark` swaps the green for the mint that shows on the forest; a className gives it another size.
 */
export function Signature({ className, onDark = false }: { className?: string; onDark?: boolean }) {
  return (
    <span aria-hidden="true"
      className={cn('block shrink-0', className ?? 'h-[3px] w-8', onDark
        ? 'bg-[linear-gradient(90deg,var(--color-mint-300)_0_78%,var(--color-signal)_78%)]'
        : 'bg-[linear-gradient(90deg,var(--color-brand)_0_78%,var(--color-signal-deep)_78%)]')} />
  );
}
