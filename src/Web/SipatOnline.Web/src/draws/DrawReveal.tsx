import { Gift, PartyPopper } from 'lucide-react';
import { useEffect, useMemo, useRef, useState } from 'react';
import type { DrawLive } from '@/api';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';
import { Confetti } from './Confetti';
import PrizePhoto from './PrizePhoto';
import { reelOf } from './drawTimeline';
import { prizeLabel } from './drawWords';

/** Which prize of the show is on: a short line for each, the one of the moment wider. With many, the count is said. */
function Turns({ count, turn }: { count: number; turn: number }) {
  if (count < 2) return null;
  if (count > 12) return <span className="text-sm text-white/55 tabular-nums">{turn + 1} de {count}</span>;
  return <ol aria-label={`Prêmio ${turn + 1} de ${count}`} className="m-0 flex list-none gap-1.5 p-0">
    {Array.from({ length: count }, (_, index) => <li className={cn('h-1.5 rounded-full transition-[width,background-color] duration-300 ease-out',
      index === turn ? 'w-8 bg-white' : index < turn ? 'w-3 bg-signal' : 'w-3 bg-white/20')} key={index} />)}
  </ol>;
}

const face = 'size-[min(56vw,15rem)] text-[clamp(2.5rem,12vw,4.5rem)] font-display';

/**
 * One winner's turn of the show: the prize, the faces of the urn passing (the same ones on every screen, slower and
 * slower) and then who won, with paper falling. Where movement is not welcome no faces pass: the winner simply shows
 * at the same moment as everywhere else.
 */
export function DrawReveal({ live, turn, step, still }: { live: DrawLive; turn: number; step: number | null; still: boolean }) {
  const winner = live.winners[turn];
  const reel = useMemo(() => (still ? [] : reelOf(live.id, turn, live.faces, winner.personId)), [live.id, live.faces, turn, winner.personId, still]);
  const landed = step === null;
  const passing = landed ? null : reel[step] ?? null;
  const photo = live.prizeList.find(item => item.prize === winner.prize)?.photo ?? null;
  // in a participant's own screen each prize has one winner: theirs is the one of their prize
  const mine = live.mine?.prize === winner.prize;

  // paper only for a winner seen arriving: who opens the screen with the winner already on gets none
  const [burst, setBurst] = useState(0);
  const waited = useRef(false);
  useEffect(() => {
    if (!landed) { waited.current = true; return; }
    if (waited.current) { waited.current = false; setBurst(count => count + 1); }
  }, [landed]);

  return <div className="grid w-full justify-items-center gap-6 text-center sm:gap-8">
    <Confetti burst={burst} pieces={mine ? 140 : 80} />
    <p className="m-0 inline-flex max-w-full items-center gap-2 rounded-full bg-white/10 px-4 py-1.5 text-sm font-bold tracking-[0.04em] text-white uppercase ring-1 ring-white/10 ring-inset">
      <Gift aria-hidden="true" className="size-4 shrink-0 text-signal" />
      <span className="min-w-0 truncate">{prizeLabel(winner.prize, winner.prizeName)}{live.mode === 'Unit' && winner.unitName && <> · <span data-no-translate>{winner.unitName}</span></>}</span>
    </p>

    {/* on a phone the prize sits on the corner of the face; with room, beside it */}
    <div className="grid place-items-center min-[761px]:flex min-[761px]:items-center min-[761px]:gap-12">
      {photo && <PrizePhoto alt={winner.prizeName ?? `${winner.prize}º prêmio`} url={photo}
        className="z-10 col-start-1 row-start-1 size-20 translate-x-3 translate-y-3 self-end justify-self-end rounded-2xl bg-none bg-white/[0.08] shadow-[0_24px_50px_-20px_rgb(0_0_0/85%)] ring-4 ring-(--rank-deep) min-[761px]:size-44 min-[761px]:translate-none min-[761px]:rounded-3xl min-[761px]:ring-white/15" />}
      <div className="relative col-start-1 row-start-1 grid place-items-center">
        <span aria-hidden="true" className={cn('absolute -inset-3.5 rounded-full border-[3px] transition-colors duration-300',
          landed ? 'border-signal' : 'border-dashed border-signal/70 motion-safe:animate-spin motion-safe:[animation-duration:2.4s]')} />
        {landed
          ? <Avatar className={cn(face, 'bg-white/15 text-white shadow-[0_0_90px_14px] ring-8 shadow-signal/35 ring-signal motion-safe:animate-rise-in')} key="winner" name={winner.name} picture={winner.picture ?? null} />
          : passing
            ? <Avatar className={cn(face, 'bg-white/15 text-white ring-8 ring-white/15')} key={`${step}-${passing.personId}`} name={passing.name} picture={passing.picture} />
            : <span aria-hidden="true" className={cn(face, 'grid place-items-center rounded-full bg-white/[0.08] font-bold text-white/35 ring-8 ring-white/15')}>?</span>}
      </div>
    </div>

    <div className="grid min-h-[5.75rem] content-start justify-items-center gap-1.5">
      {landed ? <>
        <strong className="font-display text-[clamp(1.875rem,6.5vw,3.5rem)] leading-[1.05] font-bold text-balance text-white motion-safe:animate-rise-in" data-no-translate>{winner.name}</strong>
        <span className="text-base text-white/70 sm:text-lg" data-no-translate>{[winner.unitName, winner.sectorName].filter(Boolean).join(' · ')}</span>
        {mine && <span className="mt-2 inline-flex items-center gap-2 rounded-full bg-signal px-4 py-1.5 font-display font-bold text-forest-deep motion-safe:animate-rise-in">
          <PartyPopper aria-hidden="true" className="size-4" />É você! Parabéns!
        </span>}
      </> : <strong aria-hidden={passing ? true : undefined} className="font-display text-[clamp(1.375rem,4.5vw,2.25rem)] leading-tight font-semibold text-white/70" data-no-translate={passing ? true : undefined}>
        {passing?.name ?? 'Sorteando...'}
      </strong>}
    </div>
    <Turns count={live.winners.length} turn={turn} />
  </div>;
}
