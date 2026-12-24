import { Star, Trophy } from 'lucide-react';
import type { ReactNode } from 'react';
import { CountUp } from '@/components/ui/count-up';
import type { Shown } from './rankingEntry';
import { plural, whole } from '@/lib/format';

export function Standing({ ranking }: { ranking: Shown }) {
  const { head } = ranking;
  if (head.by !== 'people') {
    const mine = ranking.myGroup;
    const kind = head.by === 'unit' ? 'unidade' : 'setor';
    if (!mine) return <Aside title={`Você ainda não está em ${head.by === 'unit' ? 'uma unidade' : 'um setor'}`}>
      Peça à sua empresa para colocar você {head.by === 'unit' ? 'na sua unidade' : 'no seu setor'} e entre nesta disputa.
    </Aside>;
    return <Card position={mine.position}>
      <strong className="font-display text-lg leading-tight font-bold">{head.by === 'unit' ? 'Sua' : 'Seu'} {kind}: <span data-no-translate>{mine.name}</span></strong>
      <span className="text-[0.9375rem] leading-snug text-(--rank-ink)/80">
        <span className="font-bold tabular-nums">{whole(mine.average)}</span> pontos por pessoa. {mine.players} de {plural(mine.members, 'pessoa já jogou', 'pessoas já jogaram')}.
      </span>
    </Card>;
  }

  const me = ranking.me;
  // the administration reads the ranking without playing: it has no card
  if (!me) return null;
  if (me.position === null) return <Aside title={`Você tem 0 pontos${head.period === 'today' ? ' hoje' : ''}`}>
    Conclua um jogo que vale pontos, os marcados com o troféu, para entrar na lista{head.period === 'today' ? ' de hoje' : ''}.
  </Aside>;
  const gap = me.ahead ? Math.max(1, me.ahead.points - me.points + 1) : 0;
  return <Card position={me.position}>
    <strong className="font-display text-lg leading-tight font-bold"><CountUp value={me.points} /> {`${me.points === 1 ? 'ponto' : 'pontos'} ${head.scope === 'unit' ? `em ${head.myUnit ?? 'sua unidade'}` : head.scope === 'sector' ? `no setor ${head.mySector ?? ''}` : 'na empresa'}`}</strong>
    <span className="text-[0.9375rem] leading-snug text-(--rank-ink)/80">
      {me.ahead ? `${gap === 1 ? 'Falta 1 ponto' : `Faltam ${whole(gap)} pontos`} para passar ${me.ahead.name}.` : 'Você está em primeiro lugar. Continue assim!'}
    </span>
    <span className="mt-1 flex flex-wrap gap-1.5 text-[0.8125rem] font-bold">
      <span className="inline-flex items-center gap-1 rounded-full bg-(--rank-soft) px-2.5 py-1">
        <Star aria-hidden="true" className="size-3.5 text-gold-193" fill="currentColor" />{plural(me.stars, 'estrela', 'estrelas')}
      </span>
      <span className="rounded-full bg-(--rank-soft) px-2.5 py-1">{plural(me.games, 'jogo', 'jogos')}</span>
    </span>
  </Card>;
}

/** The participant's own place: white, with the position in the company's colour. */
function Card({ position, children }: { position: number; children: ReactNode }) {
  return <div className="relative overflow-hidden rounded-3xl bg-white text-(--rank-ink) shadow-[0_24px_48px_-26px_rgb(0_0_0/70%)]">
    <div className="relative z-[1] flex items-center gap-4 p-5">
      <span className="shrink-0 font-display text-[3.25rem] leading-none font-bold tabular-nums text-(--rank-strong)"><CountUp duration={0.7} value={position} />º</span>
      <div className="grid min-w-0 flex-1 gap-1">{children}</div>
    </div>
    <span aria-hidden="true" className="pointer-events-none absolute inset-y-0 left-0 hidden w-1/5 bg-linear-to-r from-transparent via-(--rank-soft) to-transparent motion-safe:block motion-safe:animate-shine" />
  </div>;
}

function Aside({ title, children }: { title: string; children: ReactNode }) {
  return <div className="flex items-start gap-3.5 rounded-3xl bg-white/8 p-5 ring-1 ring-white/14 ring-inset">
    <span aria-hidden="true" className="grid size-11 shrink-0 place-items-center rounded-full bg-(--rank-tint) text-(--rank-ink)"><Trophy className="size-5" /></span>
    <div className="grid min-w-0 gap-1">
      <strong className="font-display text-lg leading-tight font-bold text-white">{title}</strong>
      <span className="text-[0.9375rem] leading-snug text-white/75">{children}</span>
    </div>
  </div>;
}
