import { AnimatePresence, motion } from 'motion/react';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';

/** How many liked, the number rolling up with a like and down with one taken back. */
export function LikeCount({ count, liked, reduced }: { count: number; liked: boolean; reduced: boolean }) {
  return (
    <span className={cn('relative inline-grid overflow-hidden tabular-nums', liked ? 'text-forest/70' : 'text-white/70')}>
      <AnimatePresence initial={false} mode="popLayout">
        <motion.span
          animate={{ y: 0, opacity: 1 }}
          exit={reduced ? { opacity: 0 } : { y: liked ? '-100%' : '100%', opacity: 0 }}
          initial={reduced ? { opacity: 0 } : { y: liked ? '100%' : '-100%', opacity: 0 }}
          key={count}
          transition={{ duration: 0.25, ease: easeOut }}
        >{count.toLocaleString('pt-BR')}</motion.span>
      </AnimatePresence>
    </span>
  );
}
