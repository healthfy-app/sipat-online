import { cn } from '@/lib/utils';
import { percentOf } from './dashboardText';
import { groupColors, groupLabels, groupOrder, peopleOf } from './units/unitGroups';
import type { Standing } from './whereAreThey';

export default function PeopleSplit({ standing, selected, onSelect }: { standing: Standing; selected: string | null; onSelect: (key: string) => void }) {
  const labels = groupLabels(standing);
  const parts = groupOrder.map(group => ({ group, key: `group:${group}`, label: labels[group], count: peopleOf(standing, group).size, color: groupColors[group] }));
  return (
    <div className="grid gap-4">
      <span aria-hidden="true" className="flex h-3 gap-0.5 overflow-hidden rounded-full bg-muted">
        {parts.filter(part => part.count > 0).map(part => <span className="h-full first:rounded-l-full last:rounded-r-full" key={part.key}
          style={{ width: `${(part.count / standing.people) * 100}%`, backgroundColor: part.color }} />)}
      </span>
      <ul aria-label="Pessoas por situação" className="-mx-2 my-0 grid list-none gap-1 p-0">
        {parts.map(part => (
          <li key={part.key}>
            <button aria-pressed={selected === part.key}
              className={cn('m-0 flex w-full cursor-pointer items-center gap-2.5 rounded-md border-0 bg-transparent px-2 py-2 text-left text-sm text-foreground hover:bg-muted/60 disabled:cursor-default disabled:hover:bg-transparent', selected === part.key && 'bg-muted')}
              disabled={part.count === 0} onClick={() => onSelect(part.key)} type="button">
              <span aria-hidden="true" className="size-2.5 shrink-0 rounded-full" style={{ backgroundColor: part.color }} />
              <span className="min-w-0 flex-1">{part.label}</span>
              <strong className="font-semibold tabular-nums">{part.count.toLocaleString('pt-BR')}</strong>
              <span className="w-10 text-right text-xs tabular-nums text-muted-foreground">{`${percentOf(part.count, standing.people)}%`}</span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}
