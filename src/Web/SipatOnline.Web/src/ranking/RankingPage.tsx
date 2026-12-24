import { MotionConfig, motion } from 'motion/react';
import { Gift, RefreshCw, Star, Trophy, Users } from 'lucide-react';
import { useEffect, useState, type ReactNode } from 'react';
import type { RankingBy, RankingPeriod, RankingScope } from '@/api';
import { prefersReducedMotion } from '@/games/gameKit';
import { cn } from '@/lib/utils';
import { Board } from './Board';
import { RankingMessage, RankingSkeleton } from './RankingMessage';
import { rise } from './rise';
import { ActionButton, Eyebrow, Segmented, Stage } from './Stage';
import { Standing } from './Standing';
import { useRanking, type SampleRanking } from './useRanking';

export type { SampleRanking };
export { rise };

/**
 * The games ranking, for the participant: a page of its own, without the portal's side bar, on a deep shade of the
 * company's colour. It opens on the whole company; the participant can look at their unit or sector, at today only, and
 * at how the sectors and the units are doing against each other. Each person stands there as the character they chose.
 */
export default function RankingPage({ tenantName, tenantLogo, brandColor, back = { to: '/learning', label: 'Meus treinamentos' }, sample, embedded = false, asOperation = false }: {
  tenantName: string; tenantLogo?: string | null;
  /** The company's colour, which the whole page is made from. */
  brandColor?: string | null;
  /** A made-up ranking instead of the company's. */
  sample?: SampleRanking;
  /** Inside another page, which has the way back and the main landmark; `asOperation`: seen by the operation, with no card of its own. */
  embedded?: boolean; asOperation?: boolean;
  /** Where the page came from: the trainings for a participant, the company's overview for who only manages it. */
  back?: { to: string; label: string };
}) {
  const [by, setBy] = useState<RankingBy>('people');
  const [scope, setScope] = useState<RankingScope>('all');
  const [period, setPeriod] = useState<RankingPeriod>('all');
  // how many of the first ones the list shows: the dots open twenty more each time, and a new view starts again
  const [top, setTop] = useState(10);
  useEffect(() => { setTop(10); }, [by, scope, period]);
  const { data, error, loading, reload } = useRanking(by, scope, period, top, sample, asOperation);
  const reduced = prefersReducedMotion();
  const shown = data && data.visible !== false ? data : null;
  const head = shown?.head ?? null;

  const byOptions: { value: RankingBy; label: string }[] = [
    { value: 'people', label: 'Pessoas' },
    ...(head?.showGroups && head.hasSectors ? [{ value: 'sector' as const, label: 'Setores' }] : []),
    ...(head?.showGroups && head.hasUnits ? [{ value: 'unit' as const, label: 'Unidades' }] : []),
  ];
  const scopeOptions: { value: RankingScope; label: string }[] = by === 'unit' ? [] : [
    { value: 'all', label: 'Toda a empresa' },
    ...(head?.canScopeUnit ? [{ value: 'unit' as const, label: 'Minha unidade' }] : []),
    ...(by === 'people' && head?.canScopeSector ? [{ value: 'sector' as const, label: 'Meu setor' }] : []),
  ];
  const chooseBy = (next: RankingBy) => {
    setBy(next);
    // a sector is compared inside the company or the unit; the units, inside the company
    if (next === 'unit' || (next === 'sector' && scope === 'sector')) setScope('all');
  };

  return <MotionConfig reducedMotion="user">
    <Stage back={back} brandColor={brandColor} embedded={embedded} tenantLogo={tenantLogo} tenantName={tenantName}>
      <div className={cn('mt-4 grid grid-cols-[minmax(0,1fr)] gap-5 lg:mt-8 lg:grid-cols-[minmax(0,23rem)_minmax(0,1fr)] lg:gap-14')}>
        <motion.div animate="shown" className="grid grid-cols-[minmax(0,1fr)] content-start gap-5 max-lg:contents lg:sticky lg:top-8 lg:self-start" initial={reduced ? false : 'hidden'}
          transition={{ staggerChildren: 0.07 }}>
          <motion.div className="grid min-w-0 grid-cols-[minmax(0,1fr)] justify-items-start gap-2.5 max-lg:order-1" variants={rise}>
            <Eyebrow icon={Trophy} named>{tenantName}</Eyebrow>
            <h1 className="m-0 font-display text-[clamp(2rem,7vw,2.875rem)] leading-[1.04] font-bold tracking-[-0.02em] text-balance text-white">Ranking dos jogos</h1>
            <p className="m-0 max-w-prose text-[1.0625rem] leading-snug text-white/75 max-sm:text-base">
              Cada jogo concluído soma pontos para você{head?.showGroups && head.hasSectors ? ', para o seu setor' : ''}{head?.showGroups && head.hasUnits ? ' e para a sua unidade' : ''}.
            </p>
          </motion.div>

          {/* a made-up ranking has nobody's own place */}
          {shown && !sample && !asOperation && <motion.div className="max-lg:order-2" variants={rise}><Standing ranking={shown} /></motion.div>}

          {shown && <motion.div className="grid justify-items-start gap-2 max-lg:order-4" variants={rise}>
            {byOptions.length > 1 && <Segmented label="O que comparar" onChange={chooseBy} options={byOptions} value={by} />}
            {scopeOptions.length > 1 && <Segmented label="Onde comparar" onChange={setScope} options={scopeOptions} size="sm" value={scope} />}
            <Segmented label="Período" onChange={setPeriod} options={[{ value: 'all', label: 'Geral' }, { value: 'today', label: 'Hoje' }]} size="sm" value={period} />
          </motion.div>}

          {head?.prize && <motion.p className="m-0 flex items-start gap-3 rounded-2xl bg-white/8 p-4 text-[0.9375rem] text-white/90 ring-1 ring-white/12 ring-inset max-lg:order-6" variants={rise}>
            <Gift aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-signal" /><span data-no-translate>{head.prize}</span>
          </motion.p>}

          {shown && <motion.ul className="m-0 grid list-none gap-2 p-0 text-sm text-white/65 max-lg:order-7" variants={rise}>
            <Rule icon={Trophy}>Valem os jogos marcados com o troféu.</Rule>
            <Rule icon={Star}>Conta o seu melhor resultado em cada jogo.</Rule>
            {head?.showGroups && (head.hasSectors || head.hasUnits) && <Rule icon={Users}>Setores e unidades disputam pela média de pontos por pessoa.</Rule>}
          </motion.ul>}
        </motion.div>

        <section aria-busy={loading} aria-label="Classificação" className="min-w-0 max-lg:order-5">
          {error && <RankingMessage action={<ActionButton onClick={reload}><RefreshCw aria-hidden="true" className="size-4" />Tentar de novo</ActionButton>}
            text={error} title="O ranking não abriu" />}
          {data?.visible === false && <RankingMessage text="A empresa ainda não abriu o ranking. Seus pontos continuam sendo contados nos jogos que valem."
            title="Ranking fechado" />}
          {!data && !error && <RankingSkeleton />}
          {shown && <div className={cn('transition-opacity duration-200', loading && 'opacity-60')}><Board more={sample ? undefined : after => setTop(current => Math.min(500, Math.max(current, after) + 20))} ranking={shown} reduced={reduced} /></div>}
        </section>

      </div>
    </Stage>
  </MotionConfig>;
}

function Rule({ icon: Icon, children }: { icon: typeof Trophy; children: ReactNode }) {
  return <li className="flex items-start gap-2.5"><Icon aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-(--rank-tint)" />{children}</li>;
}

