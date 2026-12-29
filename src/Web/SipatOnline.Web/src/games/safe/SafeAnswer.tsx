import { motion } from 'motion/react';
import { Check, X } from 'lucide-react';
import type { GameCard } from '@/api';
import { cn } from '@/lib/utils';
import { prefersReducedMotion } from '../gameKit';

/** The other side of the card: whether it was right, and why. The why is what is learned here: it is written to be read. */
export function SafeAnswer({ card, correct, timedOut, compact = false, className }: {
  card: GameCard; correct: boolean; timedOut: boolean; /** Over the picture of the camera, where there is less room. */ compact?: boolean; className?: string;
}) {
  const size = compact ? 'text-[0.9375rem]' : 'text-base';
  return <motion.div
    animate={{ opacity: 1, scale: 1, rotateY: 0 }}
    className={cn('grid content-center justify-items-center gap-3 rounded-3xl border-2 p-6 text-center text-foreground shadow-overlay select-none',
      correct ? 'border-success bg-success-soft' : 'border-destructive bg-destructive-soft', className)}
    initial={prefersReducedMotion() ? false : { opacity: 0, scale: 0.92, rotateY: -25 }} role="status"
    transition={{ type: 'spring', stiffness: 320, damping: 24 }}>
    <span aria-hidden="true" className={cn('grid size-12 place-items-center rounded-full text-white', correct ? 'bg-success' : 'bg-destructive')}>
      {correct ? <Check className="size-6" /> : <X className="size-6" />}
    </span>
    <p className={cn('m-0 text-lg font-bold', correct ? 'text-success' : 'text-destructive')}>
      {correct ? 'Acertou!' : timedOut ? 'O tempo acabou.' : 'Não foi dessa vez.'} {card.safe ? 'É seguro.' : 'É arriscado.'}
    </p>
    <p className={cn('m-0 leading-snug font-semibold [text-wrap:balance]', size)} data-no-translate>{card.text}</p>
    {card.explanation && <p className={cn('m-0 leading-snug text-foreground/80 [text-wrap:balance]', size)} data-no-translate>{card.explanation}</p>}
  </motion.div>;
}
