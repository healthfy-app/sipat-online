import type { Draw, DrawRound } from '@/api';
import { cn } from '@/lib/utils';
import { DrawRoundWinner } from './DrawRoundWinner';
import PrizePhoto from '@/draws/PrizePhoto';
import { prizePhotoOf, whereDrawn } from '@/draws/drawWords';

/** Every round of the draw, by urn, each with its prize and what it came to. */
export function DrawRounds({ draw, running, rollingRound, onPerson }: {
  draw: Draw;
  onPerson: (personId: string) => void;
  running: boolean;
  /** The round being drawn right now keeps its secret on the list until the stage shows it. */
  rollingRound: number | null;
}) {
  const groups = [...new Set(draw.rounds.map(whereDrawn))].map(name => ({ name, rounds: draw.rounds.filter(round => whereDrawn(round) === name) }));
  const hidden = (round: DrawRound) => round.index === rollingRound;

  return (
    <section className="grid gap-4">
      <h2 className="m-0 text-base font-semibold">{draw.status === 'Published' ? 'Ganhadores' : 'Rodadas'}</h2>
      {groups.map(group => <div className="grid gap-2" key={group.name}>
        {groups.length > 1 && <h3 className="m-0 text-sm font-semibold text-muted-foreground" data-no-translate={group.rounds[0].unitName ? true : undefined}>{group.name}</h3>}
        <ol className="m-0 grid list-none gap-2 p-0">
          {group.rounds.map(round => <li className={cn('flex items-center gap-3 rounded-lg bg-card p-3 shadow-card', round.index === draw.currentRound && running && 'ring-2 ring-signal')} key={round.index}>
            {prizePhotoOf(draw.prizeList, round.prize)
              ? <span className="relative shrink-0">
                <PrizePhoto alt={round.prizeName ?? `${round.prize}º prêmio`} className="size-12 rounded-lg" url={prizePhotoOf(draw.prizeList, round.prize)} />
                <span className={cn('absolute -top-1.5 -left-1.5 grid size-6 place-items-center rounded-full text-[0.6875rem] font-bold shadow', round.winner && !hidden(round) ? 'bg-signal text-forest-deep' : 'bg-card text-muted-foreground')}>{round.prize}º</span>
              </span>
              : <span className={cn('grid size-9 shrink-0 place-items-center rounded-full text-sm font-bold', round.winner && !hidden(round) ? 'bg-signal text-forest-deep' : 'bg-muted text-muted-foreground')}>{round.prize}º</span>}
            <span className="grid min-w-0 gap-0.5">
              {round.prizeName && <span className="text-xs font-semibold tracking-wide text-muted-foreground uppercase" data-no-translate>{round.prizeName}</span>}
              <DrawRoundWinner onPerson={onPerson} round={hidden(round) ? { ...round, winner: null, absent: [] } : round} />
            </span>
          </li>)}
        </ol>
      </div>)}
    </section>
  );
}
