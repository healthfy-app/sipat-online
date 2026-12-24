import { motion } from 'motion/react';
import { Star, Trophy, Users } from 'lucide-react';
import type { ReactNode } from 'react';
import type { Shown } from './rankingEntry';
import { rise } from './rise';

/** How the points are counted. */
export function RankingRules({ head }: { head: Shown['head'] }) {
  return <motion.ul className="m-0 grid list-none gap-2 p-0 text-sm text-white/65 max-lg:order-7" variants={rise}>
    <Rule icon={Trophy}>Valem os jogos marcados com o troféu.</Rule>
    <Rule icon={Star}>Conta o seu melhor resultado em cada jogo.</Rule>
    {head.showGroups && (head.hasSectors || head.hasUnits) && <Rule icon={Users}>Setores e unidades disputam pela média de pontos por pessoa.</Rule>}
  </motion.ul>;
}

function Rule({ icon: Icon, children }: { icon: typeof Trophy; children: ReactNode }) {
  return <li className="flex items-start gap-2.5"><Icon aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-(--rank-tint)" />{children}</li>;
}
