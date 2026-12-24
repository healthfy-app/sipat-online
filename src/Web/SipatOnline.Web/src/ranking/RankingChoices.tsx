import { motion } from 'motion/react';
import type { RankingBy, RankingPeriod, RankingScope } from '@/api';
import type { Shown } from './rankingEntry';
import { rise } from './rise';
import { Segmented } from './Stage';

/** The choices over the list: what to compare, where and over which days; only what the company has. */
export function RankingChoices({ head, view, onBy, onScope, onPeriod }: {
  head: Shown['head'];
  view: { by: RankingBy; scope: RankingScope; period: RankingPeriod };
  onBy: (by: RankingBy) => void;
  onScope: (scope: RankingScope) => void;
  onPeriod: (period: RankingPeriod) => void;
}) {
  const { by, scope, period } = view;
  const byOptions: { value: RankingBy; label: string }[] = [
    { value: 'people', label: 'Pessoas' },
    ...(head.showGroups && head.hasSectors ? [{ value: 'sector' as const, label: 'Setores' }] : []),
    ...(head.showGroups && head.hasUnits ? [{ value: 'unit' as const, label: 'Unidades' }] : []),
  ];
  const scopeOptions: { value: RankingScope; label: string }[] = by === 'unit' ? [] : [
    { value: 'all', label: 'Toda a empresa' },
    ...(head.canScopeUnit ? [{ value: 'unit' as const, label: 'Minha unidade' }] : []),
    ...(by === 'people' && head.canScopeSector ? [{ value: 'sector' as const, label: 'Meu setor' }] : []),
  ];

  return <motion.div className="grid justify-items-start gap-2 max-lg:order-4" variants={rise}>
    {byOptions.length > 1 && <Segmented label="O que comparar" onChange={onBy} options={byOptions} value={by} />}
    {scopeOptions.length > 1 && <Segmented label="Onde comparar" onChange={onScope} options={scopeOptions} size="sm" value={scope} />}
    <Segmented label="Período" onChange={onPeriod} options={[{ value: 'all', label: 'Geral' }, { value: 'today', label: 'Hoje' }]} size="sm" value={period} />
  </motion.div>;
}
