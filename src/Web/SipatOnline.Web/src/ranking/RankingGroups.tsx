import type { CompanyRankingGroup } from '@/api';
import { EmptyState } from '@/components/ui/page';
import { cn } from '@/lib/utils';
import { Panel, Place } from './RankingParts';
import { percent } from './companyRankingText';
import { whole } from '@/lib/format';

export default function Groups({ groups, kind, empty, showWithin = false, highlight }: { groups: CompanyRankingGroup[]; kind: string; empty: string; showWithin?: boolean; highlight?: string | null }) {
  const best = Math.max(1, ...groups.map(group => group.average));
  if (groups.length === 0) return <EmptyState description="Coloque os colaboradores em unidades e setores para ver esta disputa." title={empty} />;
  return <>
    <Panel>
      <table className="m-0 w-full min-w-[38rem] border-collapse text-sm">
        <thead><tr className="text-left text-[0.6875rem] font-semibold tracking-[0.06em] text-muted-foreground uppercase [&>th]:px-4 [&>th]:py-2.5">
          <th scope="col">Posição</th><th scope="col">{kind}</th>{showWithin && <th scope="col">Unidade</th>}
          <th className="text-right" scope="col">Pessoas</th><th className="text-right" scope="col">Jogaram</th>
          <th className="text-right" scope="col">Total de pontos</th><th className="w-52" scope="col">Média por pessoa</th>
        </tr></thead>
        <tbody>
          {groups.map(group => <tr className={cn('border-t border-border [&>td]:px-4 [&>td]:py-2.5', highlight && group.unitId === highlight && 'bg-accent')} key={`${group.unitId}-${group.sectorId}`}>
            <td><Place position={group.position} /></td>
            <td className="font-semibold" data-no-translate>{group.name}</td>
            {showWithin && <td className="text-muted-foreground" data-no-translate>{group.within ?? '—'}</td>}
            <td className="text-right tabular-nums">{whole(group.members)}</td>
            <td className="text-right tabular-nums">{whole(group.players)} <span className="text-muted-foreground">({percent(group.players, group.members)}%)</span></td>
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
