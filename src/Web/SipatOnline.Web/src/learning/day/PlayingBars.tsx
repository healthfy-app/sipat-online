import { cn } from '@/lib/utils';

/** The small bars of the video that is playing: the one thing that loops, still for who asked for less movement. */
export function PlayingBars() {
  const bar = 'h-full flex-1 origin-bottom rounded-[2px] bg-current [transform:scaleY(.45)] motion-safe:animate-learning-bars';
  return <span className="inline-flex h-[0.9rem] w-[14px] flex-none items-end gap-[2px]">
    <i className={bar} /><i className={cn(bar, 'motion-safe:[animation-delay:150ms]')} /><i className={cn(bar, 'motion-safe:[animation-delay:300ms]')} />
  </span>;
}
