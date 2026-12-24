import { MotionConfig, motion } from 'motion/react';
import { Gift } from 'lucide-react';
import { prefersReducedMotion } from '@/games/gameKit';
import { cn } from '@/lib/utils';
import { RankingChoices } from './RankingChoices';
import { RankingIntro } from './RankingIntro';
import { RankingRules } from './RankingRules';
import { RankingStandings } from './RankingStandings';
import { rise } from './rise';
import { Stage } from './Stage';
import { Standing } from './Standing';
import { useRanking, type SampleRanking } from './useRanking';
import { useRankingView } from './useRankingView';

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
  const { view, chooseBy, setScope, setPeriod, openMore } = useRankingView();
  const { data, error, loading, reload } = useRanking(view, sample, asOperation);
  const reduced = prefersReducedMotion();
  const shown = data && data.visible !== false ? data : null;
  const head = shown?.head ?? null;

  return <MotionConfig reducedMotion="user">
    <Stage back={back} brandColor={brandColor} embedded={embedded} tenantLogo={tenantLogo} tenantName={tenantName}>
      <div className={cn('mt-4 grid grid-cols-[minmax(0,1fr)] gap-5 lg:mt-8 lg:grid-cols-[minmax(0,23rem)_minmax(0,1fr)] lg:gap-14')}>
        <motion.div animate="shown" className="grid grid-cols-[minmax(0,1fr)] content-start gap-5 max-lg:contents lg:sticky lg:top-8 lg:self-start" initial={reduced ? false : 'hidden'}
          transition={{ staggerChildren: 0.07 }}>
          <RankingIntro head={head} tenantName={tenantName} />

          {/* a made-up ranking has nobody's own place */}
          {shown && !sample && !asOperation && <motion.div className="max-lg:order-2" variants={rise}><Standing ranking={shown} /></motion.div>}

          {shown && <RankingChoices head={shown.head} onBy={chooseBy} onPeriod={setPeriod} onScope={setScope} view={view} />}

          {head?.prize && <motion.p className="m-0 flex items-start gap-3 rounded-2xl bg-white/8 p-4 text-[0.9375rem] text-white/90 ring-1 ring-white/12 ring-inset max-lg:order-6" variants={rise}>
            <Gift aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-signal" /><span data-no-translate>{head.prize}</span>
          </motion.p>}

          {shown && <RankingRules head={shown.head} />}
        </motion.div>

        <RankingStandings data={data} error={error} loading={loading} more={sample ? undefined : openMore} reduced={reduced} reload={reload} />

      </div>
    </Stage>
  </MotionConfig>;
}
