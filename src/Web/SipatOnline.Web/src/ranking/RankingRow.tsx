import { Star } from 'lucide-react';
import { motion } from 'motion/react';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';
import { RankingAvatar } from './RankingAvatar';
import type { Entry } from './rankingEntry';
import { whole } from '@/lib/format';

/** The dots where the list skips some positions: tapping them shows the ones hidden there. */
export function MoreDots({ onClick }: { onClick?: () => void }) {
  const dots = [0, 1, 2].map(dot => <span className="size-1.5 rounded-full bg-current" key={dot} />);
  if (!onClick) return <li aria-hidden="true" className="flex justify-center gap-1.5 border-t border-mist-68 py-1.5 text-mist-184">{dots}</li>;
  return <li className="border-t border-mist-68">
    <button aria-label="Mostrar mais posições" className="m-0 flex min-h-9 w-full cursor-pointer items-center justify-center gap-1.5 border-0 bg-transparent text-moss-293 transition-colors hover:bg-(--rank-soft) hover:text-(--rank-strong) focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-(--rank-strong)"
      onClick={onClick} title="Mostrar mais posições" type="button">{dots}</button>
  </li>;
}

export function RankingRow({ entry, index, first, jumped, people, mine, best, reduced, more }: {
  entry: Entry; index: number; first: boolean; jumped: boolean; people: boolean; mine: string; best: number; reduced: boolean;
  more?: () => void;
}) {
  const delay = 0.3 + Math.min(index, 10) * 0.045;
  return <>
    {/* the list skips from the first ones to where the participant is */}
    {jumped && <MoreDots onClick={more} />}
    <motion.li animate={{ opacity: 1, x: 0 }} className={cn('relative flex items-center gap-3 px-4 py-2.5 sm:px-5', !first && 'border-t border-mist-68', entry.mine && 'bg-(--rank-soft)')}
      initial={reduced ? false : { opacity: 0, x: 18 }} transition={{ delay, duration: 0.4, ease: easeOut }}>
      {entry.mine && <span aria-hidden="true" className="absolute inset-y-2 left-0 w-1 rounded-r-full bg-(--rank-strong)" />}
      <span className="w-9 shrink-0 font-display text-base font-bold tabular-nums text-moss-506">{entry.position}º</span>
      <RankingAvatar className={cn('size-10 text-sm text-white', entry.mine ? 'bg-(--rank-strong)' : 'bg-(--rank-ink)')} key={entry.picture} name={entry.name} picture={entry.picture} />
      <span className="grid min-w-0 flex-1 gap-0.5">
        <strong className="flex min-w-0 items-center gap-1.5 text-base leading-tight font-bold">
          <span className="truncate" data-no-translate>{entry.name}</span>
          {entry.mine && <span className="shrink-0 rounded-full bg-(--rank-strong) px-2 py-0.5 text-[0.6875rem] leading-tight font-bold tracking-[0.04em] text-white uppercase">{mine}</span>}
        </strong>
        <span className="flex min-w-0 items-center gap-1 text-[0.8125rem] leading-tight text-moss-506">
          {people && !!entry.stars && <span className="inline-flex shrink-0 items-center gap-0.5 font-semibold text-gold-478">
            <Star aria-hidden="true" className="size-3 text-gold-193" fill="currentColor" /><span className="tabular-nums">{entry.stars}</span>
            <span className="sr-only"> estrelas</span>{entry.detail && <span aria-hidden="true"> ·</span>}
          </span>}
          <span className="truncate">
            {entry.detail && <span data-no-translate>{entry.detail}</span>}{!people && <>{entry.detail && ' · '}{`${entry.players} de ${entry.members} jogaram`}</>}
          </span>
        </span>
        {!people && <span aria-hidden="true" className="mt-1 block h-1.5 overflow-hidden rounded-full bg-mist-78">
          <motion.span animate={{ width: `${Math.max(3, Math.round(entry.value / best * 100))}%` }} className="block h-full rounded-full bg-(--rank-strong)"
            initial={reduced ? false : { width: 0 }} transition={{ delay: delay + 0.1, duration: 0.7, ease: easeOut }} />
        </span>}
      </span>
      <span className="grid shrink-0 justify-items-end leading-tight">
        <strong className="font-display text-lg font-bold tabular-nums">{whole(entry.value)}</strong>
        <span className="text-xs text-moss-506">{people ? 'pontos' : 'por pessoa'}</span>
      </span>
    </motion.li>
  </>;
}
