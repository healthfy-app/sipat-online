import { Heart } from 'lucide-react';
import { motion } from 'motion/react';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';
import { heartRed } from './commentStyles';

/** The little hearts and sparks that fly out of the button when it is liked. */
const burst = [
  { x: -30, y: -22 }, { x: -10, y: -34 }, { x: 14, y: -32 }, { x: 32, y: -18 }, { x: -24, y: 14 }, { x: 28, y: 12 },
];

/** The heart of the like button: it beats and throws sparks on a new like (`popped` counts them). */
export function LikeHeart({ liked, popped, reduced }: { liked: boolean; popped: number; reduced: boolean }) {
  return (
    <span className="relative grid size-5 place-items-center">
      <motion.span
        animate={popped > 0 && liked && !reduced ? { scale: [1, 1.45, 0.9, 1] } : { scale: 1 }}
        className="grid place-items-center"
        key={popped}
        transition={{ duration: 0.45, ease: easeOut }}
      >
        <Heart aria-hidden="true" className="size-5" fill={liked ? heartRed : 'none'} stroke={liked ? heartRed : 'currentColor'} strokeWidth={2.25} />
      </motion.span>
      {!reduced && popped > 0 && liked && <span aria-hidden="true" className="pointer-events-none absolute inset-0" key={`burst-${popped}`}>
        {burst.map((spot, index) => <motion.span
          animate={{ x: spot.x, y: spot.y, scale: [0, 1, 0.6], opacity: [0, 1, 0] }}
          className={cn('absolute top-1/2 left-1/2 -mt-1 -ml-1 size-2 rounded-full', index % 2 ? 'bg-signal' : 'bg-heart')}
          initial={{ x: 0, y: 0, scale: 0, opacity: 0 }}
          key={index}
          transition={{ duration: 0.6, delay: 0.05 + index * 0.015, ease: [0.2, 0.7, 0.4, 1] }}
        />)}
      </span>}
    </span>
  );
}
