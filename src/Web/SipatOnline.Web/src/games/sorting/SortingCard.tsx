import { useDraggable } from '@dnd-kit/core';
import { motion } from 'motion/react';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';
import { prefersReducedMotion } from '../gameKit';

const paper = 'grid place-items-center rounded-3xl bg-white text-center font-display font-bold text-forest-deep [overflow-wrap:anywhere] hyphens-auto';

/** The card of the turn on the top of the deck, held to be taken to its box. */
export function SortingCard({ text, turn, behind, state }: {
  text: string; turn: number;
  /** How many cards are still under it. */
  behind: number;
  state: 'idle' | 'right' | 'wrong';
}) {
  const { setNodeRef, listeners, isDragging } = useDraggable({ id: `card-${turn}`, disabled: state !== 'idle' });
  const reduced = prefersReducedMotion();
  return <div className="relative mx-auto grid h-34 w-full max-w-sm touch-none select-none @lg:h-40" ref={setNodeRef} {...listeners}>
    {[2, 1].map(depth => depth <= behind && <span aria-hidden="true" className="absolute inset-0 rounded-3xl bg-white" key={depth}
      style={{ transform: `translateY(${depth * 8}px) scale(${1 - depth * 0.05})`, opacity: 0.55 - depth * 0.18 }} />)}
    {!isDragging && <motion.p animate={state === 'right' ? { opacity: 0, y: 130, scale: 0.4 } : state === 'wrong' && !reduced ? { opacity: 1, y: 0, scale: 1, x: [0, -8, 8, -5, 5, 0] } : { opacity: 1, y: 0, scale: 1 }}
      className={cn(paper, 'relative m-0 px-6 leading-snug text-balance shadow-[0_24px_48px_-24px_rgb(0_0_0/85%)]', text.length > 60 ? 'text-lg' : 'text-xl @lg:text-2xl',
        state === 'idle' ? 'cursor-grab active:cursor-grabbing' : state === 'wrong' && 'bg-coral-51')}
      data-no-translate initial={reduced ? false : { opacity: 0, y: -22, scale: 0.94 }} key={turn} transition={{ duration: 0.38, ease: easeOut }}>{text}</motion.p>}
  </div>;
}

/** The same card in the hand: smaller, for the boxes to be seen. */
export function CarriedCard({ text }: { text: string }) {
  return <span className={cn(paper, 'absolute top-1/2 left-1/2 w-max max-w-52 -translate-1/2 -rotate-3 px-4 py-3 text-base leading-snug shadow-[0_26px_40px_-16px_rgb(0_0_0/80%)]')} data-no-translate>{text}</span>;
}
