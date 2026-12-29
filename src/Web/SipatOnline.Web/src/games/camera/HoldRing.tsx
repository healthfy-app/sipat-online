import type { ReactNode } from 'react';
import { motion, type MotionValue } from 'motion/react';
import { cn } from '@/lib/utils';

/** The ring that fills while a gesture is held: full, it is done. */
export function HoldRing({ fill, className, children }: { fill: MotionValue<number>; className?: string; children?: ReactNode }) {
  return <span aria-hidden="true" className={cn('grid place-items-center rounded-full bg-forest-deep/80 *:[grid-area:1/1]', className)}>
    <svg className="size-full -rotate-90 fill-none" strokeWidth="5" viewBox="0 0 48 48">
      <circle className="stroke-white/22" cx="24" cy="24" r="20" />
      <motion.circle className="stroke-signal" cx="24" cy="24" r="20" style={{ pathLength: fill }} />
    </svg>
    <span className="grid place-items-center">{children}</span>
  </span>;
}
