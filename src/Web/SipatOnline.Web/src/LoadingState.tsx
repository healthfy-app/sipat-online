import { useEffect, useRef, useState, type ReactNode } from 'react';
import { cn } from '@/lib/utils';

/** The turning gear and what is being loaded. `compact` is for a wait inside a box that already has its own content. */
export default function LoadingState({ children, className, compact = false }: { children: ReactNode; className?: string; compact?: boolean }) {
  const element = useRef<HTMLDivElement>(null);
  const [paused, setPaused] = useState(false);
  useEffect(() => {
    let visible = true;
    const update = () => setPaused(!visible || document.visibilityState === 'hidden');
    const observer = typeof IntersectionObserver === 'undefined' ? null : new IntersectionObserver(entries => {
      visible = entries[0]?.isIntersecting ?? false;
      update();
    });
    if (element.current) observer?.observe(element.current);
    document.addEventListener('visibilitychange', update);
    update();
    return () => { observer?.disconnect(); document.removeEventListener('visibilitychange', update); };
  }, []);
  return <div ref={element} className={cn('group/loading flex min-h-28 items-center justify-center gap-4 p-6 text-left text-muted-foreground', compact && 'min-h-0 justify-start px-0 py-3', className)}
    data-motion-paused={paused} role="status" aria-live="polite">
    <span className={cn('relative grid place-items-center text-primary-strong', compact ? 'size-8 flex-[0_0_2rem]' : 'size-12 flex-[0_0_3rem]')} aria-hidden="true">
      {/* the gear stops while it is out of sight; who asked for less movement sees it breathe instead of turn */}
      <img className={cn('block origin-center motion-safe:animate-loading-gear motion-safe:group-data-[motion-paused=true]/loading:[animation-play-state:paused] motion-reduce:animate-loading-pulse!', compact ? 'size-8' : 'size-12')} src="/favicon.svg" alt="" width="48" height="48" />
    </span>
    <span>{children}</span>
  </div>;
}
