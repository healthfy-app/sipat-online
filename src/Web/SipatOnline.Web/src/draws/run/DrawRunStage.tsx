import { Gift, Trophy, UserX } from 'lucide-react';
import type { Draw, DrawRound } from '@/api';
import { Button } from '@/components/ui/button';
import { DrillNumber } from '@/drill/DrillNumber';
import { plural, whole } from '@/lib/format';
import { DrawRoundWinner } from './DrawRoundWinner';
import PrizePhoto from '@/draws/PrizePhoto';
import { prizeLabel, prizePhotoOf, whereDrawn } from '@/draws/drawWords';

/** The round of the moment on a stage: the prize, the urn or the winner, and what is done next. */
export function DrawRunStage({ draw, stage, current, shownLast, rolling, busy, onPick, onNext, onSkip, onUrn }: {
  draw: Draw;
  stage: DrawRound;
  /** The round that waits for its winner, if any. */
  current: DrawRound | null;
  /** The round drawn last, still on the stage. */
  shownLast: DrawRound | null;
  rolling: boolean;
  busy: boolean;
  /** `absent`: the winner on the stage who is not there, so someone else is drawn. */
  onPick: (round: number, absent?: string) => void;
  onNext: () => void;
  onSkip: (round: number) => void;
  /** Who can still be drawn in the round. */
  onUrn: (round: number) => void;
}) {
  const photo = prizePhotoOf(draw.prizeList, stage.prize);
  return (
    <section aria-live="polite" className="grid justify-items-center gap-4 rounded-2xl bg-[radial-gradient(120%_90%_at_50%_0%,var(--color-sipat)_0%,var(--color-forest-deep)_70%)] px-5 py-8 text-center text-white">
      <span className="inline-flex items-center gap-2 rounded-full bg-white/10 px-3 py-1 text-xs font-semibold tracking-wide uppercase">
        <Gift aria-hidden="true" className="size-3.5 text-signal" /><span>{prizeLabel(stage.prize, stage.prizeName)} · <span data-no-translate={stage.unitName ? true : undefined}>{whereDrawn(stage)}</span></span>
      </span>
      {photo && <PrizePhoto alt={stage.prizeName ?? `${stage.prize}º prêmio`} className="size-32 rounded-2xl shadow-[0_18px_40px_-18px_rgb(0_0_0/80%)] ring-4 ring-white/15 sm:size-40" url={photo} />}
      {rolling
        ? <div className="grid justify-items-center gap-3 py-2">
          <Trophy aria-hidden="true" className="size-14 animate-bounce text-signal motion-reduce:animate-none" />
          <strong className="text-xl">Sorteando...</strong>
        </div>
        : stage.winner
          ? <div className="grid justify-items-center gap-3 animate-rise-in motion-reduce:animate-none">
            <Trophy aria-hidden="true" className="size-12 text-signal" />
            <DrawRoundWinner big round={stage} />
          </div>
          : <div className="grid justify-items-center gap-1 py-2">
            <DrillNumber className="grid justify-items-center gap-1 text-center text-white" onOpen={() => onUrn(stage.index)} value={stage.left}>
              <strong className="text-4xl">{whole(stage.left)}</strong>{' '}
              <span className="text-sm text-white/70">{stage.left === 1 ? 'pessoa na urna' : 'pessoas na urna'}</span>
            </DrillNumber>
            {draw.chances === 'PerDay' && <span className="text-sm text-white/70 tabular-nums">{plural(stage.leftChances, 'chance', 'chances')}</span>}
          </div>}
      {!rolling && <div className="flex flex-wrap justify-center gap-2">
        {stage.winner && shownLast?.index === stage.index && <Button className="border-white/30 bg-transparent text-white hover:bg-white/10" disabled={busy} onClick={() => onPick(stage.index, stage.winner?.personId)} variant="outline">
          <UserX aria-hidden="true" />Não está presente: sortear outra pessoa
        </Button>}
        {current && (stage.winner || stage.skipped) && <Button className="bg-signal text-forest-deep hover:bg-signal/90" onClick={onNext}>Próximo prêmio</Button>}
        {current && !stage.winner && !stage.skipped && (current.left > 0
          ? <Button className="h-12 bg-signal px-8 text-base text-forest-deep hover:bg-signal/90" disabled={busy} onClick={() => onPick(current.index)}>Sortear</Button>
          : <Button className="bg-white text-forest-deep hover:bg-white/90" disabled={busy} onClick={() => onSkip(current.index)}>Ninguém mais na urna: pular</Button>)}
      </div>}
    </section>
);
}
