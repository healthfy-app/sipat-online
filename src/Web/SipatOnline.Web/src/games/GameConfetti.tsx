import { useState } from 'react';
import { motion } from 'motion/react';
import { cn } from '@/lib/utils';

const confettiColors = ['bg-signal', 'bg-mint', 'bg-fern-270', 'bg-white', 'bg-coral-270'];

/** The paper that falls on a good result. */
export function GameConfetti() {
  const [pieces] = useState(() => Array.from({ length: 42 }, (_, index) => ({
    id: index,
    x: (Math.random() - 0.5) * 640,
    y: 260 + Math.random() * 220,
    rotate: (Math.random() - 0.5) * 720,
    delay: Math.random() * 0.25,
    color: confettiColors[index % confettiColors.length],
    wide: index % 3 === 0,
  })));
  return <div aria-hidden="true" className="pointer-events-none absolute inset-x-0 top-6 flex justify-center">
    {pieces.map(piece => <motion.span animate={{ x: piece.x, y: piece.y, rotate: piece.rotate, opacity: [1, 1, 0] }}
      className={cn('absolute rounded-[2px]', piece.wide ? 'h-2 w-3' : 'h-3 w-1.5', piece.color)} initial={{ x: 0, y: 0, opacity: 1 }} key={piece.id}
      transition={{ duration: 1.6, delay: piece.delay, ease: [0.2, 0.7, 0.4, 1] }} />)}
  </div>;
}
