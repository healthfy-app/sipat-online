import { Check, Plus, Settings2, TriangleAlert } from 'lucide-react';
import { Link } from 'react-router-dom';
import { NO_UNIT, type Place, type RegistryItem } from '@/api';
import { DropdownMenuContent, DropdownMenuItem } from '@/components/ui/dropdown-menu';
import { Input } from '@/components/ui/input';
import { whole } from '@/lib/format';
import { cn } from '@/lib/utils';

/** From this many units on, the list opens with a field to search it. */
const searchFrom = 8;
const lower = (text: string) => text.toLocaleLowerCase('pt-BR');

/** What opens from the switcher: every place with how many people it has, the search and the way to where units are made. */
export default function PlaceList({ place, units, people, unplacedCount, mine, names, query, manageHref, onQuery, onSelect }: {
  place: Place; units: RegistryItem[]; people: number; unplacedCount: number; mine: boolean;
  /** What "no unit chosen" and "of no unit" are called. */
  names: { whole: string; unplaced: string };
  query: string; manageHref?: string; onQuery: (query: string) => void; onSelect: (place: Place) => void;
}) {
  const shown = units.filter(item => lower(item.name).includes(lower(query.trim())));
  const option = (id: Place, name: string, count: number | null, warn = false) => <DropdownMenuItem className="items-start" key={id ?? 'all'} onSelect={() => onSelect(id)}>
    {warn && <TriangleAlert aria-hidden="true" className="mt-0.5 text-warning!" />}
    <span className="min-w-0 flex-1 [overflow-wrap:anywhere] line-clamp-2 leading-snug" data-no-translate={id !== null && id !== NO_UNIT ? true : undefined} title={name}>{name}</span>
    {/* how many people it has: said by the label of the list's numbers, not by the option's name */}
    {count !== null && <span aria-hidden="true" className="shrink-0 text-xs leading-5 tabular-nums text-muted-foreground">{whole(count)}</span>}
    <Check aria-hidden="true" className={cn('mt-0.5', id !== place && 'invisible')} />
  </DropdownMenuItem>;

  return (
    <DropdownMenuContent align="start" className="flex max-h-[min(26rem,70vh)] w-[min(20rem,calc(100vw-1.5rem))] flex-col p-0">
      {units.length >= searchFrom && <div className="border-b border-border p-1.5">
        {/* typing here is searching, not the menu's own jump-to-letter */}
        <Input aria-label="Buscar unidade" autoFocus onChange={event => onQuery(event.target.value)} onKeyDown={event => { if (event.key !== 'Escape' && event.key !== 'ArrowDown') event.stopPropagation(); }}
          placeholder="Buscar unidade" type="search" value={query} />
      </div>}
      <div className="min-h-0 flex-1 overflow-y-auto p-1">
        {query.trim() === '' && option(null, names.whole, units.length > 0 ? people : null)}
        {shown.map(item => option(item.id, item.name, item.peopleCount))}
        {units.length === 0 && <p className="m-0 px-2.5 py-2 text-[0.8125rem] leading-snug text-muted-foreground">A empresa ainda não tem unidades.</p>}
        {units.length > 0 && shown.length === 0 && <p className="m-0 px-2.5 py-2 text-[0.8125rem] text-muted-foreground">Nenhuma unidade com esse nome.</p>}
        {/* apart from the units, because it is none of them */}
        {unplacedCount > 0 && query.trim() === '' && <div className="mt-1 border-t border-border pt-1">{option(NO_UNIT, names.unplaced, unplacedCount, true)}</div>}
      </div>
      {manageHref && <div className="border-t border-border p-1">
        <DropdownMenuItem asChild>
          <Link className="font-semibold text-primary no-underline" to={manageHref}>
            {units.length === 0 && !mine ? <Plus aria-hidden="true" /> : <Settings2 aria-hidden="true" />}
            {mine ? 'Setores das unidades' : units.length === 0 ? 'Criar unidades' : 'Unidades e setores'}
          </Link>
        </DropdownMenuItem>
      </div>}
    </DropdownMenuContent>
  );
}
