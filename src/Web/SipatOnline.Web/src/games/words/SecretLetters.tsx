import { motion } from 'motion/react';
import { cn } from '@/lib/utils';
import { prefersReducedMotion } from '../gameKit';
import { boardWord } from './boardWord';

/** The word being found out: a tile for each letter, all of them open at the end. Each part of it stays in one line. */
export function SecretLetters({ shown, open, over, solved }: { shown: string; open: string[]; over: boolean; solved: boolean }) {
  const parts = shown.split(/[^\p{L}]+/u).filter(Boolean);
  const reduced = prefersReducedMotion();
  return <div aria-label={over ? shown : `Palavra de ${boardWord(shown).length} letras`} className="mt-1 flex flex-wrap justify-center gap-x-4 gap-y-2" data-no-translate={over || undefined} role="img">
    {parts.map((part, at) => <span aria-hidden="true" className="flex w-full max-w-fit justify-center gap-1 @lg:gap-1.5" key={at}>
      {[...part].map((letter, place) => {
        const known = open.includes(boardWord(letter));
        return <motion.span animate={known && !reduced ? { rotateX: [90, 0] } : { rotateX: 0 }} key={`${shown}-${place}-${known}`} transition={{ duration: 0.3 }}
          className={cn('grid h-12 w-10 min-w-0 shrink place-items-center rounded-lg font-display leading-none font-bold uppercase @lg:h-14 @lg:w-12', part.length > 9 ? 'text-lg @lg:text-2xl' : 'text-2xl @lg:text-3xl',
            known ? solved ? 'bg-action-soft text-action-deep' : 'bg-forest text-white' : over ? 'bg-coral-51 text-danger' : 'bg-mist-62')} data-no-translate>
          {known || over ? letter : ''}
        </motion.span>;
      })}
    </span>)}
  </div>;
}
