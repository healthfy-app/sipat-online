import { cn } from '../lib/cn';
import { SeasonMark } from '../season/SeasonMark';

/**
 * The SIPAT Online mark and name. The mark is the favicon, the same gear the platform shows as its own logo. At
 * Christmas and at New Year the one at the top of the page dresses up; the footer's, the light one, stays as it is.
 */
export function Logo({ light = false, className }: { light?: boolean; className?: string }) {
  return (
    <span className={cn('flex shrink-0 items-center gap-2 sm:gap-2.5', className)}>
      <span className="relative shrink-0">
        <img src="/favicon.svg" alt="" width={48} height={48} className="size-9 sm:size-11" />
        {!light && <SeasonMark />}
      </span>
      <span className={cn('font-display text-lg font-extrabold whitespace-nowrap tracking-[-0.02em] sm:text-[21px]', light ? 'text-white' : 'text-ink')}>SIPAT Online</span>
    </span>
  );
}
