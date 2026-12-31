import type { DrawRound } from '@/api';
import { DrillText } from '@/drill/DrillNumber';
import { cn } from '@/lib/utils';

/** What a round of the draw came to: who won it, or why nobody did yet. With `onPerson` the name opens them. */
export function DrawRoundWinner({ round, big = false, onPerson }: { round: DrawRound; big?: boolean; onPerson?: (personId: string) => void }) {
  if (round.skipped) return <span className="text-sm text-muted-foreground">Rodada pulada: ninguém mais na urna.</span>;
  if (!round.winner) return <span className="text-sm text-muted-foreground">Aguardando o sorteio</span>;
  const { personId, name, unitName, sectorName } = round.winner;
  const details = [unitName, sectorName].filter(Boolean).join(' · ');
  return <span className="grid gap-0.5">
    <strong className={cn('leading-tight', big ? 'text-2xl text-white sm:text-3xl' : 'text-[0.9375rem]')}>
      {onPerson ? <DrillText className="text-foreground" onOpen={() => onPerson(personId)} says="Ver andamento"><span data-no-translate>{name}</span></DrillText> : <span data-no-translate>{name}</span>}
    </strong>
    {details && <span className={cn('text-sm', big ? 'text-white/70' : 'text-muted-foreground')} data-no-translate>{details}</span>}
    {round.absent.length > 0 && <span className={cn('text-xs', big ? 'text-white/60' : 'text-muted-foreground')}>Não estava presente: <span data-no-translate>{round.absent.join(', ')}</span></span>}
  </span>;
}
