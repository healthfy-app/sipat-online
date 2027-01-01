import { Link } from 'react-router-dom';
import { NO_UNIT } from '@/api';
import { PlaceUnplaced } from '@/collaborators/UnplacedNotice';
import { SortHead, useSort, sorted, type SortValue } from '@/components/ui/sort';
import { unitKey } from '@/dashboard/drill/peopleGroups';
import DashboardPanel from '@/dashboard/DashboardPanel';
import { pluralize } from '@/dashboard/dashboardText';
import { DrillNumber } from '@/drill/DrillNumber';
import { cn } from '@/lib/utils';
import { useUnitScope } from '@/trainings/audience/unitScope';
import type { UnitGroup, UnitRow } from './byUnit';
import { groupOrder } from './unitGroups';

type Column = 'name' | 'coordinator' | 'people' | UnitGroup | 'percent';

/** How each unit that receives the training is doing, with who coordinates it. `onOpen` is given which people to show. */
export default function UnitBoard({ unitRows, labels: unitLabels, coordinators, onOpen, onError, onPlaced }: {
  unitRows: readonly UnitRow[]; labels: Record<UnitGroup, string>; coordinators: ReadonlyMap<string, string[]>;
  onOpen: (key: string) => void; onError: (message: string) => void; onPlaced: (message: string) => Promise<void>;
}) {
  const unitScope = useUnitScope();
  // it opens by the unit that needs the most attention; whatever the order, the people with no unit come last
  const sort = useSort<Column>('percent', 'ascending', key => (key === 'name' || key === 'coordinator' ? 'ascending' : 'descending'));
  const values: Record<Column, (row: UnitRow) => SortValue> = {
    name: row => row.name,
    coordinator: row => (row.unitId ? coordinators.get(row.unitId)?.join(', ') : null),
    people: row => row.people.size,
    ok: row => row.groups.ok.size,
    behind: row => row.groups.behind.size,
    'not-started': row => row.groups['not-started'].size,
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
              {groupOrder.map(group => <SortHead className="text-right" column={group} key={group} sort={sort}>{unitLabels[group]}</SortHead>)}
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
              <td className="text-right tabular-nums"><DrillNumber onOpen={() => onOpen(unitKey(row.unitId))} value={row.people.size} /></td>
              {groupOrder.map(group => {
                const { size } = row.groups[group];
                return <td className="text-right tabular-nums" key={group}>
                  <DrillNumber className={cn(group === 'behind' && size > 0 && 'font-semibold text-warning')} onOpen={() => onOpen(unitKey(row.unitId, group))} value={size} />
                </td>;
              })}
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
