import type { Ref } from 'react';
import { motion } from 'motion/react';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';
import { prefersReducedMotion } from '../gameKit';
import type { Halves } from './cutting';

/** What was done to the card: it waits, it was cut in two, it was let go, or it was judged wrong. */
export type CardFate = { is: 'waiting' } | { is: 'cut'; halves: Halves } | { is: 'gone' } | { is: 'missed' };

/** A situation in the air, until somebody cuts it or lets it go. */
export function CutCard({ text, safe, fate, ref }: { text: string; safe: boolean; fate: CardFate; ref: Ref<HTMLDivElement> }) {
  const reduced = prefersReducedMotion();
  const face = <p className={cn('relative m-0 grid min-h-36 place-items-center rounded-3xl bg-white px-6 py-7 text-center font-display leading-snug font-bold text-balance text-forest-deep [overflow-wrap:anywhere]',
    text.length > 90 ? 'text-lg' : 'text-xl @lg:text-2xl', fate.is === 'missed' && 'bg-coral-51 ring-4 ring-coral-162')} data-no-translate>{text}</p>;
  if (fate.is === 'cut') return <div className="relative w-full max-w-sm">
    {fate.halves.shapes.map((shape, place) => {
      const way = place === 0 ? 1 : -1;
      const { x, y } = fate.halves.away;
      // reduced, the halves are only apart; otherwise they come apart and fall
      const apart = { x: x * way * 16, y: y * way * 16, rotate: way * 3 };
      return <motion.div animate={reduced ? { opacity: 0 } : { x: [0, apart.x, apart.x * 5], y: [0, apart.y, apart.y * 2 + 230], rotate: [0, apart.rotate, way * 22], opacity: [1, 1, 0] }}
        aria-hidden={place === 1 || undefined} className={cn(place === 1 && 'absolute inset-0')} key={shape} style={reduced ? { translate: `${apart.x}px ${apart.y}px`, rotate: `${apart.rotate}deg` } : undefined}
        transition={reduced ? { duration: 0.35, delay: 0.55 } : { duration: 0.85, times: [0, 0.22, 1], ease: 'easeIn' }}>
        <div style={{ clipPath: shape }}>{face}</div>
      </motion.div>;
    })}
  </div>;
  return <motion.div animate={fate.is === 'gone' ? { opacity: 0, y: -170, scale: 0.9 } : { opacity: 1, y: 0, scale: 1 }} className="relative w-full max-w-sm shadow-[0_24px_48px_-24px_rgb(0_0_0/85%)]"
    initial={reduced ? { opacity: 0 } : { opacity: 0, y: 130, scale: 0.9 }} ref={ref} transition={{ duration: fate.is === 'gone' ? 0.4 : 0.45, ease: easeOut }}>
    {face}
    {/* what it really was, over a card judged wrong */}
    {fate.is === 'missed' && <span className={cn('absolute -top-4 left-1/2 w-max -translate-x-1/2 rounded-full px-4 py-1.5 font-display text-base font-bold text-forest-deep', safe ? 'bg-mint' : 'bg-coral-162')}>{safe ? 'É seguro.' : 'É arriscado.'}</span>}
  </motion.div>;
}
