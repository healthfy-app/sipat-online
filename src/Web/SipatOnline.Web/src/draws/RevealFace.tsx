import type { DrawFace, DrawWinner } from '@/api';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';

const face = 'size-[min(56vw,15rem)] text-[clamp(2.5rem,12vw,4.5rem)] font-display';

/** The face on the stage: the winner once it lands, the ones of the urn passing before that. */
export function RevealFace({ winner, passing, step }: { winner: DrawWinner; passing: DrawFace | null; step: number | null }) {
  const landed = step === null;
  return (
    <div className="relative col-start-1 row-start-1 grid place-items-center">
      <span aria-hidden="true" className={cn('absolute -inset-3.5 rounded-full border-[3px] transition-colors duration-300',
        landed ? 'border-signal' : 'border-dashed border-signal/70 motion-safe:animate-spin motion-safe:[animation-duration:2.4s]')} />
      {landed
        ? <Avatar className={cn(face, 'bg-white/15 text-white shadow-[0_0_90px_14px] ring-8 shadow-signal/35 ring-signal motion-safe:animate-rise-in')} key="winner" name={winner.name} picture={winner.picture ?? null} />
        : passing
          ? <Avatar className={cn(face, 'bg-white/15 text-white ring-8 ring-white/15')} key={`${step}-${passing.personId}`} name={passing.name} picture={passing.picture} />
          : <span aria-hidden="true" className={cn(face, 'grid place-items-center rounded-full bg-white/[0.08] font-bold text-white/35 ring-8 ring-white/15')}>?</span>}
    </div>
  );
}
