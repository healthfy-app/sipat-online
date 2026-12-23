import { motion } from 'motion/react';
import { useState } from 'react';
import { cn } from '@/lib/utils';

const confettiColors = ['#ffd166', 'var(--rank-tint)', '#ffffff', 'var(--rank-strong)', '#ffd166'];
export function Confetti() {
  const [pieces] = useState(() => Array.from({ length: 40 }, (_, index) => ({
    id: index,
    x: (Math.random() - 0.5) * 620,
    y: 220 + Math.random() * 280,
    rotate: (Math.random() - 0.5) * 720,
    delay: 0.9 + Math.random() * 0.3,
    color: confettiColors[index % confettiColors.length],
    wide: index % 3 === 0,
  })));
  return <div aria-hidden="true" className="pointer-events-none absolute inset-x-0 top-12 z-10 flex justify-center">
    {pieces.map(piece => <motion.span animate={{ x: piece.x, y: piece.y, rotate: piece.rotate, opacity: [0, 1, 1, 0] }}
      className={cn('absolute rounded-[2px]', piece.wide ? 'h-2 w-3' : 'h-3 w-1.5')} initial={{ x: 0, y: 0, opacity: 0 }} key={piece.id}
      style={{ backgroundColor: piece.color }} transition={{ duration: 1.9, delay: piece.delay, ease: [0.2, 0.7, 0.4, 1] }} />)}
  </div>;
}
