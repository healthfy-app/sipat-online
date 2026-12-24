import { cn } from './lib/utils';

export default function AchievementMark({ animate = false, className }: { animate?: boolean; className?: string }) {
  return <svg className={cn('block size-[3rem] shrink-0 overflow-visible text-primary-strong', animate && 'motion-safe:animate-achievement-stamp', className)}
    data-celebrating={animate || undefined} viewBox="0 0 48 48" aria-hidden="true" fill="none">
    <circle className={cn('stroke-current [stroke-dasharray:1] [stroke-width:1.5]', animate && 'motion-safe:animate-achievement-ring')} cx="24" cy="24" r="21" pathLength="1" />
    <path className={cn('stroke-current [stroke-dasharray:1] [stroke-linecap:round] [stroke-linejoin:round] [stroke-width:3]', animate && 'motion-safe:animate-achievement-check')} d="m14 24 7 7 14-15" pathLength="1" />
  </svg>;
}
