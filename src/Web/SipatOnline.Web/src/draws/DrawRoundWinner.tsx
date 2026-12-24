import type { DrawRound } from '@/api';
import { cn } from '@/lib/utils';

/** What a round of the draw came to: who won it, or why nobody did yet. */
export function DrawRoundWinner({ round, big = false }: { round: DrawRound; big?: boolean }) {
  if (round.skipped) return <span className="text-sm text-muted-foreground">Rodada pulada: ninguém mais na urna.</span>;
  if (!round.winner) return <span className="text-sm text-muted-foreground">Aguardando o sorteio</span>;
  const details = [round.winner.unitName, round.winner.sectorName].filter(Boolean).join(' · ');
  return <span className="grid gap-0.5">
    <strong className={cn('leading-tight', big ? 'text-2xl text-white sm:text-3xl' : 'text-[0.9375rem]')} data-no-translate>{round.winner.name}</strong>
    {details && <span className={cn('text-sm', big ? 'text-white/70' : 'text-muted-foreground')} data-no-translate>{details}</span>}
    {round.absent.length > 0 && <span className={cn('text-xs', big ? 'text-white/60' : 'text-muted-foreground')}>Não estava presente: <span data-no-translate>{round.absent.join(', ')}</span></span>}
  </span>;
}
