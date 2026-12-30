import { Link } from 'react-router-dom';
import { NO_UNIT } from '@/api';
import { PlaceUnplaced } from '@/collaborators/UnplacedNotice';
import { SortHead, useSort, sorted, type SortValue } from '@/components/ui/sort';
import { cn } from '@/lib/utils';
import { useUnitScope } from '@/trainings/audience/unitScope';
import type { byUnit, UnitGroup } from './byUnit';
import DashboardPanel from '@/dashboard/DashboardPanel';
import { pluralize } from '@/dashboard/dashboardText';

type Column = 'name' | 'coordinator' | 'people' | 'ok' | 'behind' | 'notStarted' | 'percent';
type Row = ReturnType<typeof byUnit>[number];

/** How each unit that receives the training is doing, with who coordinates it. */
export default function UnitBoard({ unitRows, labels: unitLabels, pendingColumn, coordinators, onError, onPlaced }: {
  unitRows: ReturnType<typeof byUnit>; labels: Record<UnitGroup, string>;
  /** The middle column's name: it changes with where the training is. */
  pendingColumn: string; coordinators: ReadonlyMap<string, string[]>; onError: (message: string) => void; onPlaced: (message: string) => Promise<void>;
}) {
  const unitScope = useUnitScope();
  // it opens by the unit that needs the most attention; whatever the order, the people with no unit come last
  const sort = useSort<Column>('percent', 'ascending', key => (key === 'name' || key === 'coordinator' ? 'ascending' : 'descending'));
  const values: Record<Column, (row: Row) => SortValue> = {
    name: row => row.name,
    coordinator: row => (row.unitId ? coordinators.get(row.unitId)?.join(', ') : null),
    people: row => row.people,
    ok: row => row.ok,
    behind: row => row.behind,
    notStarted: row => row.notStarted,
    percent: row => row.okPercent,
  };
  const shown = [...sorted(unitRows.filter(row => row.unitId !== null), values[sort.key], sort.direction), ...unitRows.filter(row => row.unitId === null)];
  return (
    <DashboardPanel count={pluralize(unitRows.filter(row => row.unitId !== null).length, 'unidade', 'unidades')} id="by-unit-title" title="Por unidade">
      <div className="overflow-x-auto">
        <table aria-labelledby="by-unit-title" className="m-0 w-full min-w-[34rem] border-collapse text-sm">
          <thead>
            <tr className="text-left text-xs font-semibold text-muted-foreground [&>th]:px-2 [&>th]:pb-2">
              <SortHead column="name" sort={sort}>Unidade</SortHead>
              {!unitScope.mine && <SortHead column="coordinator" sort={sort}>Coordenador</SortHead>}
              <SortHead className="text-right" column="people" sort={sort}>Pessoas</SortHead>
              <SortHead className="text-right" column="ok" sort={sort}>{unitLabels.ok}</SortHead>
              <SortHead className="text-right" column="behind" sort={sort}>{pendingColumn}</SortHead>
              <SortHead className="text-right" column="notStarted" sort={sort}>{unitLabels['not-started']}</SortHead>
              <SortHead className="w-40" column="percent" sort={sort}>{unitLabels.ok === 'Em dia' ? '% em dia' : '% concluído'}</SortHead>
            </tr>
          </thead>
          <tbody>
            {shown.map(row => <tr className={cn('border-t border-border [&>td]:px-2 [&>td]:py-2.5', row.unitId === null && 'border-t-2 bg-warning-soft/50')} key={row.unitId ?? 'none'}>
              <td>
                {/* the row is the way into the unit: it chooses it on the switch at the top (one put away is not there to be chosen) */}
                {row.unitId === null || unitScope.units.some(unit => unit.id === row.unitId)
                  ? <button className="m-0 cursor-pointer border-0 bg-transparent p-0 text-left text-sm font-semibold text-primary underline-offset-2 hover:underline"
                    onClick={() => unitScope.setPlace(row.unitId ?? NO_UNIT)} title={`Ver só ${row.name}`} type="button"><span data-no-translate={row.unitId ? true : undefined}>{row.name}</span></button>
                  : <span className="text-muted-foreground"><span data-no-translate>{row.name}</span> <span className="text-xs">desativada</span></span>}
                {row.unitId === null && <PlaceUnplaced className="ml-2" onError={onError} onPlaced={onPlaced} size="sm" variant="ghost" />}
              </td>
              {!unitScope.mine && <td className="max-w-56">
                {row.unitId === null ? <span className="text-muted-foreground">—</span>
                  : (coordinators.get(row.unitId) ?? []).length > 0 ? <span className="line-clamp-2" data-no-translate>{coordinators.get(row.unitId)!.join(', ')}</span>
                    : <Link className="text-warning underline-offset-2 hover:underline" to="/admin/administracao">Sem coordenador</Link>}
              </td>}
              <td className="text-right tabular-nums">{row.people}</td>
              <td className="text-right tabular-nums">{row.ok}</td>
              <td className={cn('text-right tabular-nums', row.behind > 0 && 'font-semibold text-warning')}>{row.behind}</td>
              <td className="text-right tabular-nums">{row.notStarted}</td>
              <td>
                <div aria-label={`${row.okPercent}% ${unitLabels.ok === 'Em dia' ? 'em dia' : 'concluído'}`} aria-valuemax={100} aria-valuemin={0} aria-valuenow={row.okPercent} className="flex items-center gap-2" role="progressbar">
                  <span aria-hidden="true" className="h-1.5 flex-1 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary" style={{ width: `${row.okPercent}%` }} /></span>
                  <strong className="w-10 text-right text-xs tabular-nums">{row.okPercent}%</strong>
                </div>
              </td>
            </tr>)}
          </tbody>
        </table>
      </div>
    </DashboardPanel>
  );
}
