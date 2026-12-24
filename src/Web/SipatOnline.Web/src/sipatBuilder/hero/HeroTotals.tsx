import { Clock, Film, Gamepad2 } from 'lucide-react';
import { CountUp } from '@/components/ui/count-up';
import { HeroStats } from '@/components/ui/hero';
import { extrasSuffix } from '@/courseEditor/courseFormat';
import { isLocked, type PlanLock } from '@/plans/offers';
import { LockTag } from '@/plans/PlanPieces';
import type { totalsOf } from '@/sipatBuilder/builderDays';
import { formatSpan } from '@/sipatBuilder/model';

/** What the days of the board add up to. */
export default function HeroTotals({ company, days, totals, capabilities, ask }: {
  company: boolean; days: number; totals: ReturnType<typeof totalsOf>; capabilities: Parameters<typeof isLocked>[0]; ask: (lock: PlanLock) => void;
}) {
  return (
    <HeroStats aria-label="Resumo do treinamento" className="short:gap-x-3 max-[760px]:mt-1 max-[760px]:grid max-[760px]:basis-full max-[760px]:grid-cols-2 max-[760px]:gap-2 max-[760px]:*:min-w-0 max-[760px]:*:flex-wrap max-[760px]:*:rounded-xl max-[760px]:*:bg-muted max-[760px]:*:px-3 max-[760px]:*:py-2 max-[760px]:*:text-sm">
      <li><strong><CountUp duration={0.6} value={days} /></strong> {days === 1 ? 'dia' : 'dias'}</li>
      <li><Film aria-hidden="true" /><strong><CountUp duration={0.6} value={totals.videos} /></strong> {totals.videos === 1 ? 'vídeo' : 'vídeos'}{extrasSuffix(totals.extras)}</li>
      {company && isLocked(capabilities, 'games')
        ? <li><button className="m-0 inline-flex cursor-pointer items-center gap-1.5 border-0 bg-transparent p-0 text-inherit underline-offset-4 hover:underline" onClick={() => ask('games')} type="button"><Gamepad2 aria-hidden="true" />Jogos <LockTag compact lock="games" /></button></li>
        : <li><Gamepad2 aria-hidden="true" /><strong><CountUp duration={0.6} value={totals.games} /></strong> {totals.games === 1 ? 'jogo' : 'jogos'}</li>}
      <li><Clock aria-hidden="true" />{totals.time > 0 ? formatSpan(totals.time) : 'sem vídeos'}</li>
    </HeroStats>
  );
}
