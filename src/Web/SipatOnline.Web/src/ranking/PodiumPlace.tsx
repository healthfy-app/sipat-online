import { motion } from 'motion/react';
import { CountUp } from '@/components/ui/count-up';
import { Sparkle } from '@/components/ui/sparkle';
import { BuddyPicture } from '@/learning/buddy/BuddyPicture';
import { draws3d, savesData } from '@/learning/buddy/device';
import { findLook, standIn } from '@/learning/buddy/look';
import { podium } from '@/learning/buddy/shots';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';
import { Crown } from 'lucide-react';
import { useState } from 'react';
import { RankingAvatar } from './RankingAvatar';
import type { Entry } from './rankingEntry';

const steps = {
  1: { order: 2, height: '7.75rem', figure: 'h-36 sm:h-40', avatar: 'size-[4.5rem] text-xl ring-4 ring-signal', step: 'bg-linear-to-b from-signal to-gold-215 text-gold-703' },
  2: { order: 1, height: '5.75rem', figure: 'h-28 sm:h-32', avatar: 'size-14 text-base ring-2 ring-white/70', step: 'bg-linear-to-b from-white/22 to-white/10 text-white' },
  3: { order: 0, height: '4.5rem', figure: 'h-26 sm:h-30', avatar: 'size-14 text-base ring-2 ring-white/45', step: 'bg-linear-to-b from-white/14 to-white/6 text-white' },
} as const;

export function PodiumPlace({ entry, people, mine, reduced }: { entry: Entry; people: boolean; mine: string; reduced: boolean }) {
  const place = steps[entry.position as 1 | 2 | 3];
  // the three of the podium stand there as their characters; who chose none gets a neutral one
  const look = people ? (entry.avatar ? findLook(entry.avatar) : standIn(entry.name)) : null;
  // where the device does not draw them, each is their own picture or initials
  const [drawn, setDrawn] = useState(() => draws3d() && !savesData());
  const figure = drawn ? look : null;
  // third arrives, then second, then the first
  const delay = 0.15 + place.order * 0.16;
  return <li className="flex min-w-0 flex-col items-center text-center">
    <motion.div animate={{ opacity: 1, y: 0, scale: 1 }} className="relative grid justify-items-center" initial={reduced ? false : { opacity: 0, y: 18, scale: 0.8 }}
      transition={{ delay: delay + 0.2, type: 'spring', stiffness: 320, damping: 20 }}>
      {entry.position === 1 && <>
        <motion.span animate={{ opacity: 1, y: 0, rotate: 0 }} aria-hidden="true" className={cn('absolute z-10 text-signal drop-shadow-[0_4px_10px_--alpha(var(--color-signal)/55%)]', figure ? '-top-5' : '-top-7')}
          initial={reduced ? false : { opacity: 0, y: -22, rotate: -18 }} transition={{ delay: delay + 0.55, type: 'spring', stiffness: 300, damping: 14 }}>
          <Crown className="size-7" fill="currentColor" />
        </motion.span>
        <Sparkle className="absolute -top-2 -right-4 size-3.5 text-signal opacity-0 motion-safe:animate-twinkle" />
        <Sparkle className="absolute top-8 -left-5 size-2.5 text-white opacity-0 motion-safe:animate-twinkle [animation-delay:900ms]" />
        <Sparkle className="absolute -right-6 bottom-1 size-2 text-(--rank-tint) opacity-0 motion-safe:animate-twinkle [animation-delay:1500ms]" />
      </>}
      {figure
        // the character stands on the step, with its shadow on it
        ? <span className="relative grid justify-items-center">
          <span className={cn('relative z-[1] block aspect-[3/4]', place.figure)}>
            <BuddyPicture className="drop-shadow-[0_10px_14px_rgb(0_0_0/35%)]" look={figure} onFail={() => setDrawn(false)} shot={podium[entry.position as 1 | 2 | 3]} />
          </span>
          <span aria-hidden="true" className="absolute -bottom-1 h-3 w-2/3 rounded-[50%] bg-black/35 blur-[3px]" />
        </span>
        : <RankingAvatar className={cn(place.avatar, entry.mine ? 'bg-white text-(--rank-ink)' : 'bg-white/14 text-white')} key={entry.picture} name={entry.name} picture={entry.picture} />}
    </motion.div>
    <motion.div animate={{ height: place.height }} className={cn(figure ? 'mt-0' : 'mt-2.5', 'grid w-full content-start justify-items-center overflow-hidden rounded-t-2xl pt-2.5 shadow-[inset_0_1px_0_rgb(255_255_255/35%)]', place.step)}
      initial={reduced ? false : { height: 0 }} transition={{ delay, duration: 0.7, ease: easeOut }}>
      <span className="font-display text-2xl leading-none font-bold">{entry.position}º</span>
      <span className="mt-1 text-sm leading-tight font-bold tabular-nums"><CountUp delay={delay + 0.2} value={entry.value} /> pts</span>
      {!people && <span className="text-[0.6875rem] leading-tight opacity-75">por pessoa</span>}
    </motion.div>
    <strong className="mt-2.5 line-clamp-2 max-w-full text-[0.9375rem] leading-tight font-bold [overflow-wrap:anywhere] text-white" data-no-translate>{entry.name}</strong>
    {entry.mine && <span className="mt-1 rounded-full bg-white px-2 py-0.5 text-[0.6875rem] leading-tight font-bold tracking-[0.04em] text-(--rank-ink) uppercase">{mine}</span>}
    {entry.detail && <span className="mt-0.5 line-clamp-1 max-w-full text-xs text-white/60" data-no-translate>{entry.detail}</span>}
  </li>;
}
