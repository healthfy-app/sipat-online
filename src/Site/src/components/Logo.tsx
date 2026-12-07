import { cn } from '../lib/cn';

/** The SIPAT Online mark and name. The mark is the favicon, the same gear the platform shows as its own logo. */
export function Logo({ light = false, className }: { light?: boolean; className?: string }) {
  return (
    <span className={cn('flex shrink-0 items-center gap-2 sm:gap-2.5', className)}>
      <img src="/favicon.svg" alt="" width={48} height={48} className="size-9 shrink-0 sm:size-11" />
      <span className={cn('font-display text-lg font-extrabold whitespace-nowrap tracking-[-0.02em] sm:text-[21px]', light ? 'text-white' : 'text-ink')}>SIPAT Online</span>
    </span>
  );
}
