import type { CompanyRankingGroup } from '@/api';
import { DrillNumber } from '@/drill/DrillNumber';
import { EmptyState } from '@/components/ui/page';
import { SortHead, useSort, sorted, type SortValue } from '@/components/ui/sort';
import { cn } from '@/lib/utils';
import { Panel, Place } from './RankingParts';
import { percent } from './companyRankingText';
import { whole } from '@/lib/format';
import type { RankingNumber } from './drill/rankingSteps';

type Column = 'position' | 'name' | 'within' | 'members' | 'players' | 'points' | 'average';

const values: Record<Column, (group: CompanyRankingGroup) => SortValue> = {
  position: group => group.position,
  name: group => group.name,
  within: group => group.within,
  members: group => group.members,
  players: group => group.players,
  points: group => group.points,
  average: group => group.average,
};

export default function Groups({ groups, kind, empty, showWithin = false, highlight, onPeople }: {
  groups: CompanyRankingGroup[]; kind: string; empty: string; showWithin?: boolean; highlight?: string | null;
  /** Opens who is in a number of a line. */
  onPeople: (number: RankingNumber, group: CompanyRankingGroup) => void;
}) {
  const best = Math.max(1, ...groups.map(group => group.average));
  // it opens in the order of the dispute; the position of each stays the one it has in it
  const sort = useSort<Column>('position', 'ascending', key => (key === 'position' || key === 'name' || key === 'within' ? 'ascending' : 'descending'));
  if (groups.length === 0) return <EmptyState description="Coloque os colaboradores em unidades e setores para ver esta disputa." title={empty} />;
  return <>
    <Panel>
      <table className="m-0 w-full min-w-[38rem] border-collapse text-sm">
        <thead><tr className="text-left text-[0.6875rem] font-semibold tracking-[0.06em] text-muted-foreground uppercase [&>th]:px-4 [&>th]:py-2.5">
          <SortHead column="position" sort={sort}>Posição</SortHead><SortHead column="name" sort={sort}>{kind}</SortHead>{showWithin && <SortHead column="within" sort={sort}>Unidade</SortHead>}
          <SortHead className="text-right" column="members" sort={sort}>Pessoas</SortHead><SortHead className="text-right" column="players" sort={sort}>Jogaram</SortHead>
          <SortHead className="text-right" column="points" sort={sort}>Total de pontos</SortHead><SortHead className="w-52" column="average" sort={sort}>Média por pessoa</SortHead>
        </tr></thead>
        <tbody>
          {sorted(groups, values[sort.key], sort.direction).map(group => <tr className={cn('border-t border-border [&>td]:px-4 [&>td]:py-2.5', highlight && group.unitId === highlight && 'bg-accent')} key={`${group.unitId}-${group.sectorId}`}>
            <td><Place position={group.position} /></td>
            <td className="font-semibold" data-no-translate>{group.name}</td>
            {showWithin && <td className="text-muted-foreground" data-no-translate>{group.within ?? '—'}</td>}
            <td className="text-right tabular-nums"><DrillNumber onOpen={() => onPeople('pessoas', group)} value={group.members} /></td>
            <td className="text-right tabular-nums"><DrillNumber onOpen={() => onPeople('jogaram', group)} value={group.players} /> <span className="text-muted-foreground">({percent(group.players, group.members)}%)</span></td>
            <td className="text-right tabular-nums">{whole(group.points)}</td>
            <td>
              <span className="flex items-center gap-2.5">
                <span aria-hidden="true" className="h-1.5 flex-1 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary transition-[width] duration-700 ease-out" style={{ width: `${Math.max(2, percent(group.average, best))}%` }} /></span>
                <strong className="w-14 text-right tabular-nums">{whole(group.average)}</strong>
              </span>
            </td>
          </tr>)}
        </tbody>
      </table>
    </Panel>
    <p className="m-0 text-sm text-muted-foreground">A posição usa a média de pontos por pessoa, contando todos os colaboradores, para um grupo pequeno disputar de igual com um grande.</p>
  </>;
}
