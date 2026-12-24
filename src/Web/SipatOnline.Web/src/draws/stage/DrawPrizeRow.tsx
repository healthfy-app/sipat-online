import type { DrawPrize } from '@/api';
import { cn } from '@/lib/utils';
import PrizePhoto from '@/draws/PrizePhoto';

/** The prizes of a draw on its screen, in order: each with its photo (or a gift), its place and its name. */
export function DrawPrizeRow({ prizes }: { prizes: DrawPrize[] }) {
  if (prizes.length === 0) return null;
  const few = prizes.length <= 3;
  return <section aria-label="Prêmios" className="grid w-full justify-items-center gap-4">
    <h2 className="m-0 text-[0.6875rem] font-bold tracking-[0.2em] text-white/55 uppercase sm:text-xs">{prizes.length === 1 ? 'O prêmio' : `Os ${prizes.length} prêmios`}</h2>
    <ol className="m-0 flex list-none flex-wrap justify-center gap-x-4 gap-y-5 p-0 sm:gap-x-6">
      {prizes.map(prize => <li className={cn('grid content-start justify-items-center gap-2.5 text-center', few ? 'w-32 sm:w-40' : 'w-24 sm:w-32')} key={prize.prize}>
        <span className="relative block w-full">
          <PrizePhoto alt={prize.name ?? `${prize.prize}º prêmio`} className="w-full rounded-2xl bg-none bg-white/[0.08] shadow-[0_22px_44px_-24px_rgb(0_0_0/85%)] ring-1 ring-white/15" url={prize.photo} />
          <span className="absolute -top-2 -left-2 grid size-8 place-items-center rounded-full bg-signal font-display text-sm font-bold text-forest-deep shadow-[0_6px_14px_-6px_rgb(0_0_0/70%)]">{prize.prize}º</span>
        </span>
        <span className="line-clamp-2 text-sm leading-snug font-semibold text-white/90" data-no-translate="name">{prize.name ?? `${prize.prize}º prêmio`}</span>
      </li>)}
    </ol>
  </section>;
}
