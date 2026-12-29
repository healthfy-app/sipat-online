import type { RefObject } from 'react';
import { motion } from 'motion/react';
import { ShieldAlert } from 'lucide-react';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';
import { Mirror } from './camera/Mirror';
import type { CameraSession } from './camera/readings';

/** The question on its card, arriving from the side as the next card of a deck. With the camera, the card is a mirror. */
export function QuizQuestion({ scenario, number, total, text, reduced, camera, heading }: {
  scenario: boolean; number: number; total: number; text: string; reduced: boolean; camera: CameraSession | null; heading: RefObject<HTMLHeadingElement | null>;
}) {
  const dark = scenario || !!camera;
  return (
    <motion.div animate={{ opacity: 1, x: 0 }}
      className={cn('relative overflow-hidden rounded-3xl p-5 @lg:p-7', camera && 'grid min-h-44 content-end @lg:min-h-64',
        dark ? 'bg-white/8 text-white ring-1 ring-white/14 ring-inset' : 'bg-white text-forest shadow-[0_24px_48px_-28px_rgb(0_0_0/85%)]')}
      initial={reduced ? false : { opacity: 0, x: 32 }} transition={{ duration: 0.38, ease: easeOut }}>
      {camera && <Mirror camera={camera} notice={null} shade="bg-forest-deep/10" />}
      {/* a golden light in the corner of a situation: the moment to decide */}
      {scenario && <span aria-hidden="true" className="pointer-events-none absolute -top-16 -right-16 size-44 rounded-full bg-signal/20 blur-2xl" />}
      {/* over the mirror the words bring their own dark ground, as tall as they are */}
      <div className={cn('relative', camera && '-mx-5 -mb-5 bg-linear-to-t from-forest-deep/95 via-forest-deep/80 via-75% to-transparent px-5 pt-10 pb-5 @lg:-mx-7 @lg:-mb-7 @lg:px-7 @lg:pt-14 @lg:pb-7')}>
        <p className={cn('m-0 mb-2 text-xs font-bold tracking-[0.08em] uppercase', dark ? 'text-signal' : 'text-ink-quiet')}>
          {scenario ? <span className="inline-flex items-center gap-1.5"><ShieldAlert aria-hidden="true" className="size-4" />{`Situação ${number} de ${total}`}</span>
            : `Pergunta ${number} de ${total}`}
        </p>
        <h4 className={cn('m-0 font-display text-xl leading-snug font-bold text-balance outline-none @lg:text-2xl', dark ? 'text-white' : 'text-forest-deep')} data-no-translate
          ref={heading} tabIndex={-1}>{text}</h4>
        {scenario && <p className="m-0 mt-2 text-[0.9375rem] text-white/70">O que você faz?</p>}
      </div>
    </motion.div>
  );
}
