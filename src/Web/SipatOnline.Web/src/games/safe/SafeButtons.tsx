import { motion, useTransform, type MotionValue } from 'motion/react';
import { ThumbsDown, ThumbsUp } from 'lucide-react';
import { Button } from '@/components/ui/button';

const look = 'relative h-14 overflow-hidden rounded-2xl border-transparent font-display text-base font-bold shadow-[0_16px_30px_-18px_rgb(0_0_0/80%)] *:relative';

/** The two answers. With the camera, the one the head leans to fills up while it is held: `held` goes from -1 (risky) to 1 (safe). */
export function SafeButtons({ held, onDecide }: { held: MotionValue<number>; onDecide: (safe: boolean) => void }) {
  const risky = useTransform(held, [-1, 0], [1, 0]);
  const safe = useTransform(held, [0, 1], [0, 1]);
  return <div className="mx-auto grid w-full max-w-sm grid-cols-2 gap-3">
    <Button className={`${look} text-destructive hover:border-destructive hover:bg-destructive-soft hover:text-destructive`} onClick={() => onDecide(false)} variant="outline">
      <motion.span aria-hidden="true" className="absolute! inset-0 origin-left bg-destructive/25" style={{ scaleX: risky }} /><ThumbsDown className="size-5" /><span>Arriscado</span>
    </Button>
    <Button className={`${look} text-success hover:border-success hover:bg-success-soft hover:text-success`} onClick={() => onDecide(true)} variant="outline">
      <motion.span aria-hidden="true" className="absolute! inset-0 origin-left bg-success/25" style={{ scaleX: safe }} /><span>Seguro</span><ThumbsUp className="size-5" />
    </Button>
  </div>;
}
