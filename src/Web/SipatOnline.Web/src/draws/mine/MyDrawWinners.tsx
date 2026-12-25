import { Trophy } from 'lucide-react';
import type { MyDraw } from '@/api';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';
import PrizePhoto from '@/draws/PrizePhoto';
import { prizePhotoOf } from '@/draws/drawWords';

/** Who won, the person's own line standing out. */
export function MyDrawWinners({ draw }: { draw: MyDraw }) {
  return (
    <div className="grid gap-2">
      <h3 className="m-0 text-sm font-semibold text-muted-foreground">Ganhadores{draw.unitName && <> · <span data-no-translate>{draw.unitName}</span></>}</h3>
      <ol className="m-0 grid list-none gap-1.5 p-0">
        {draw.winners.map(winner => {
          const mine = winner.prize === draw.prize && draw.won;
          return <li className={cn('flex items-center gap-3 rounded-lg px-3 py-2', mine ? 'bg-signal/20' : 'bg-muted/60')} key={`${winner.prize}-${winner.personId}`}>
            <span className="relative shrink-0">
              <Avatar className="size-11" name={winner.name} picture={winner.picture ?? null} />
              <span className={cn('absolute -right-1 -bottom-1 grid size-5 place-items-center rounded-full text-[0.625rem] font-bold shadow', mine ? 'bg-signal text-forest-deep' : 'bg-card text-foreground')}>{winner.prize}º</span>
            </span>
            <span className="grid min-w-0">
              <strong className="truncate text-sm" data-no-translate>{winner.name}</strong>
              <span className="truncate text-xs text-muted-foreground" data-no-translate={winner.prizeName ? true : undefined}>{[winner.prizeName ?? `${winner.prize}º prêmio`, winner.sectorName].filter(Boolean).join(' · ')}</span>
            </span>
            {prizePhotoOf(draw.prizeList, winner.prize) && <PrizePhoto alt={winner.prizeName ?? `${winner.prize}º prêmio`} className="ml-auto size-10 shrink-0 rounded-lg" url={prizePhotoOf(draw.prizeList, winner.prize)} />}
            {mine && <Trophy aria-hidden="true" className={cn('size-4 shrink-0 text-warning', !prizePhotoOf(draw.prizeList, winner.prize) && 'ml-auto')} />}
          </li>;
        })}
      </ol>
    </div>
  );
}
