import { ArrowRight, CircleCheck, Hourglass } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { DrawLive, DrawLiveMine } from '@/api';
import { cn } from '@/lib/utils';
import { plural } from '@/lib/format';

/** What someone still out of the urn has to do before the hour, by the draw's rule. */
function asked(live: DrawLive, mine: DrawLiveMine): string {
  if (mine.daysTotal === 0) return 'Você ainda não recebeu os dias deste treinamento.';
  if (live.rule === 'Completed') {
    const left = mine.daysTotal - mine.daysDone;
    return `${left === 1 ? 'Conclua o dia que falta' : `Conclua os ${left} dias que faltam`} antes da hora do sorteio.`;
  }
  const need = Math.max(1, Math.ceil(mine.daysTotal / 2) - mine.daysDone);
  return `Conclua mais ${plural(need, 'dia', 'dias')} antes da hora do sorteio.`;
}

/**
 * The draw for the one looking at its screen, while it waits: whether they are in the urn and with how many chances, or
 * what is still missing, with their days of the training. Once the urn was taken, it only says whether they are in it.
 */
export function DrawMine({ live, mine }: { live: DrawLive; mine: DrawLiveMine }) {
  const closed = live.status !== 'Scheduled';
  const title = mine.inUrn ? `Você está na urna${mine.unitName ? ` da ${mine.unitName}` : ''}`
    : closed ? 'Você não está neste sorteio' : 'Você ainda não está na urna';
  const line = mine.inUrn
    ? `Com ${plural(mine.chances, 'chance', 'chances')}.${!closed && live.chances === 'PerDay' && mine.daysDone < mine.daysTotal ? ' Cada dia concluído até a hora do sorteio vale mais uma.' : ''}`
    : closed ? 'A urna foi fechada quando o sorteio começou.' : asked(live, mine);

  return <section aria-label="Sua participação" className="flex w-full max-w-xl items-start gap-3.5 rounded-3xl bg-white/[0.06] p-4 text-left ring-1 ring-white/10 ring-inset sm:p-5">
    <span aria-hidden="true" className={cn('grid size-11 shrink-0 place-items-center rounded-2xl', mine.inUrn ? 'bg-mint/15 text-mint' : 'bg-signal/15 text-signal')}>
      {mine.inUrn ? <CircleCheck className="size-6" /> : <Hourglass className="size-6" />}
    </span>
    <div className="grid min-w-0 flex-1 gap-1.5">
      <strong className="font-display text-lg leading-tight font-bold text-white">{title}</strong>
      <span className="text-[0.9375rem] leading-snug text-white/75">{line}</span>
      {mine.daysTotal > 0 && <div className="mt-1.5 grid gap-1.5">
        <div aria-hidden="true" className="flex gap-1">
          {mine.daysTotal <= 12
            ? Array.from({ length: mine.daysTotal }, (_, index) => <span className={cn('h-1.5 flex-1 rounded-full', index < mine.daysDone ? 'bg-mint' : 'bg-white/15')} key={index} />)
            : <span className="h-1.5 flex-1 overflow-hidden rounded-full bg-white/15">
              <span className="block h-full rounded-full bg-mint" style={{ width: `${(mine.daysDone / mine.daysTotal) * 100}%` }} />
            </span>}
        </div>
        <span className="text-xs text-white/55 tabular-nums">
          {mine.daysDone} de {plural(mine.daysTotal, 'dia concluído', 'dias concluídos')}{live.dayNumber && !closed ? ` · contam os dias até o Dia ${live.dayNumber}` : ''}
        </span>
      </div>}
      {!mine.inUrn && !closed && mine.daysTotal > 0 && <Link className="group mt-1 inline-flex min-h-10 items-center gap-1.5 justify-self-start rounded-full bg-white px-4 font-display text-sm font-bold text-(--rank-ink) no-underline transition-transform duration-150 active:scale-[0.97] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)"
        to={`/learning/treinamentos/${live.sipatEventId}`}>
        Continuar o treinamento<ArrowRight aria-hidden="true" className="size-4 transition-transform duration-200 group-hover:translate-x-0.5" />
      </Link>}
    </div>
  </section>;
}
