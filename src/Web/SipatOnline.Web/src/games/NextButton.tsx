import { useEffect, useRef, type ReactNode } from 'react';
import { animate, motion, useMotionValue } from 'motion/react';
import { ArrowRight } from 'lucide-react';
import { cn } from '@/lib/utils';
import { stageButton } from './stageLooks';

/** The time to read so many words without hurry, in seconds; who was right already knows part of it. */
export function secondsToRead(text: string | null | undefined, right: boolean) {
  const words = text?.trim() ? text.trim().split(/\s+/).length : 0;
  return right ? 1.5 + words * 0.3 : 2 + words * 0.5;
}

/**
 * The way to the next one. Who plays with the camera has no hand on the screen: there it also goes by itself after `by`
 * seconds, filling up meanwhile, and waits while the person is away.
 */
export function NextButton({ by = null, away = false, className, onClick, children }: { by?: number | null; away?: boolean; className?: string; onClick: () => void; children: ReactNode }) {
  const gone = useMotionValue(0);
  const go = useRef(onClick);
  go.current = onClick;
  useEffect(() => {
    if (by === null || away) return;
    const clock = animate(gone, 1, { duration: by * (1 - gone.get()), ease: 'linear', onComplete: () => go.current() });
    return () => clock.stop();
  }, [by, away, gone]);
  return <button autoFocus className={cn(stageButton.gold, 'relative overflow-hidden', className)} onClick={onClick} type="button">
    {by !== null && <motion.span aria-hidden="true" className="absolute inset-0 origin-left bg-white/45" style={{ scaleX: gone }} />}
    <span className="relative inline-flex items-center gap-2">{children}<ArrowRight aria-hidden="true" className="size-4" /></span>
  </button>;
}
