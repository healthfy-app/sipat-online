import { cn } from '@/lib/utils';

export default function ProgressBar({ value, label, className, barClassName }: {
  value: number; label: string;
  /** What a screen changes in the track and in the filled part of it. */
  className?: string; barClassName?: string;
}) {
  const clampedValue = Math.min(100, Math.max(0, value));
  return (
    <div
      aria-label={label}
      aria-valuemax={100}
      aria-valuemin={0}
      aria-valuenow={clampedValue}
      aria-valuetext={`${clampedValue}%`}
      className={cn('h-[0.4rem] overflow-hidden rounded-[0.625rem] bg-border', className)}
      role="progressbar"
    >
      <span className={cn('block h-full w-full origin-left rounded-[inherit] bg-action transition-[transform] duration-320 ease-out-soft', barClassName)}
        style={{ transform: `scaleX(${clampedValue / 100})` }} />
    </div>
  );
}
