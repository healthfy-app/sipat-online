import type { ReactNode } from 'react';
import { motion, useTransform, type MotionValue, type PanInfo } from 'motion/react';
import { cn } from '@/lib/utils';

/** The stamps that show up as the card goes to a side, each on the corner that stays in sight. */
const stamp = 'absolute rounded-[.5rem] border-3 border-current bg-white/85 px-[.6rem] py-1 text-[1.05rem] font-extrabold tracking-[.06em] uppercase';

/** A situation, thrown right when it is safe and left when it is risky. `x` is where it is now and `travel` where it counts as thrown. */
export function SafeCard({ text, x, travel, onRelease, small = false, children }: {
  text: string; x: MotionValue<number>; travel: number;
  /** Told when the finger lets the card go; without it the card is not for dragging. */
  onRelease?: (info: PanInfo) => void;
  /** Over the picture of the camera, where there is less room. */
  small?: boolean; children?: ReactNode;
}) {
  const rotate = useTransform(x, [-travel * 2.2, travel * 2.2], [-14, 14]);
  const safe = useTransform(x, [travel * 0.18, travel], [0, 1]);
  const risky = useTransform(x, [-travel, -travel * 0.18], [1, 0]);
  return <motion.div
    className={cn('absolute inset-0 grid content-center justify-items-center rounded-3xl border border-border bg-card text-center text-foreground shadow-overlay select-none',
      small ? 'px-4 py-3' : 'gap-4 p-6', onRelease && 'cursor-grab touch-none active:cursor-grabbing')}
    // dragging follows the hand, so it stays on with reduced motion; only the fly-away is skipped
    drag={onRelease && 'x'} dragElastic={0.9} dragMomentum={false} onDragEnd={(_, info) => onRelease?.(info)} style={{ x, rotate }}>
    <motion.span aria-hidden="true" className={cn(stamp, 'rotate-10 text-destructive', small ? '-top-3 right-3' : 'top-5 right-5')} style={{ opacity: risky }}>Arriscado</motion.span>
    <motion.span aria-hidden="true" className={cn(stamp, '-rotate-10 text-success', small ? '-top-3 left-3' : 'top-5 left-5')} style={{ opacity: safe }}>Seguro</motion.span>
    {children}
    <h4 className={cn('m-0 font-display leading-snug font-bold [text-wrap:balance]', small ? (text.length > 90 ? 'text-base' : 'text-lg @lg:text-xl') : 'text-xl @lg:text-2xl')} data-no-translate>{text}</h4>
    {!small && <p className="m-0 text-sm text-muted-foreground">É seguro ou arriscado?</p>}
  </motion.div>;
}
