import { plural, whole } from '@/lib/format';
import type { Shown } from './rankingEntry';

/** Under the board: how many are in it. */
export function RankingCount({ ranking }: { ranking: Shown }) {
  const { by } = ranking.head;
  return <p className="m-0 text-center text-sm text-white/55">
    {by === 'people'
      ? `${plural(ranking.ranked, 'pessoa', 'pessoas')} no ranking${ranking.participants ? ` · ${whole(Math.max(0, ranking.participants - ranking.ranked))} ainda sem pontos` : ''}`
      : plural(ranking.ranked, by === 'unit' ? 'unidade' : 'setor', by === 'unit' ? 'unidades' : 'setores')}
  </p>;
}
