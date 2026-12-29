import { useDroppable } from '@dnd-kit/core';
import { motion } from 'motion/react';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';
import { prefersReducedMotion } from '../gameKit';

/** The sentence on its card, with room for the word: the whole card takes it, so nobody has to aim at the gap. */
export function GapCard({ before, word, after, number, total, open }: {
  before: string; word: string; after: string; number: number; total: number;
  /** Nobody answered yet; after that the right word is in its place, whoever put it there. */
  open: boolean;
}) {
  const { setNodeRef, isOver } = useDroppable({ id: 'gap-0', disabled: !open });
  const reduced = prefersReducedMotion();
  return <motion.div animate={{ opacity: 1, x: 0 }} initial={reduced ? false : { opacity: 0, x: 32 }} ref={setNodeRef} transition={{ duration: 0.38, ease: easeOut }}
    className={cn('rounded-3xl bg-white p-5 text-forest-deep shadow-[0_24px_48px_-28px_rgb(0_0_0/85%)] transition-shadow @lg:p-7', isOver && 'ring-4 ring-signal')}>
    <p className="m-0 mb-2 text-xs font-bold tracking-[0.08em] text-ink-quiet uppercase">{`Frase ${number} de ${total}`}</p>
    <h4 className="m-0 font-display text-xl leading-[1.75] font-bold text-pretty @lg:text-2xl @lg:leading-[1.75]" data-no-translate>
      {before}
      <motion.span animate={open || reduced ? { scale: 1 } : { scale: [1, 1.08, 1] }} transition={{ duration: 0.35 }}
        className={cn('mx-0.5 inline-block min-w-28 rounded-lg px-2.5 text-center leading-[1.45] ring-2 ring-inset',
          !open ? 'bg-action-soft text-action-deep ring-action' : isOver ? 'bg-signal-soft text-transparent ring-signal' : 'bg-mist-33 text-transparent ring-moss-188')}>
        {open ? '____' : word}
      </motion.span>
      {after}
    </h4>
  </motion.div>;
}
