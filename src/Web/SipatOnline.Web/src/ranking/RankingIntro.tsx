import { motion } from 'motion/react';
import { Trophy } from 'lucide-react';
import type { Shown } from './rankingEntry';
import { rise } from './rise';
import { Eyebrow } from './Stage';

/** The title of the ranking, and what a finished game counts for. */
export function RankingIntro({ tenantName, head }: { tenantName: string; head: Shown['head'] | null }) {
  return <motion.div className="grid min-w-0 grid-cols-[minmax(0,1fr)] justify-items-start gap-2.5 max-lg:order-1" variants={rise}>
    <Eyebrow icon={Trophy} named>{tenantName}</Eyebrow>
    <h1 className="m-0 font-display text-[clamp(2rem,7vw,2.875rem)] leading-[1.04] font-bold tracking-[-0.02em] text-balance text-white">Ranking dos jogos</h1>
    <p className="m-0 max-w-prose text-[1.0625rem] leading-snug text-white/75 max-sm:text-base">
      Cada jogo concluído soma pontos para você{head?.showGroups && head.hasSectors ? ', para o seu setor' : ''}{head?.showGroups && head.hasUnits ? ' e para a sua unidade' : ''}.
    </p>
  </motion.div>;
}
