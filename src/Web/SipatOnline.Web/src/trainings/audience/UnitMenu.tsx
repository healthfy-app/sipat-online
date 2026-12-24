import { ChevronsUpDown, MapPin, TriangleAlert } from 'lucide-react';
import { useState } from 'react';
import { DropdownMenu, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { cn } from '@/lib/utils';
import FixedUnit from './FixedUnit';
import PlaceList from './PlaceList';
import { unplacedName, useUnitScope, wholeName } from './unitScope';

/**
 * What the company is being looked at through, in the side bar right under the company's name: what is chosen here is
 * what the menu below it shows. It opens a list with how many people each place has; a long name is cut in the button
 * (and whole in its tooltip) and wraps to two lines in the list, which is wider than the bar; many units bring a field
 * to search them. Who coordinates one unit has it fixed here, without a list.
 */
export function UnitMenu({ manageHref, className }: {
  /** Where the units and their sectors are made; for a coordinator, the sectors of their units. */
  manageHref?: string; className?: string;
}) {
  const { place, unit, unplaced, units, people, unplacedCount, mine, active, setPlace } = useUnitScope();
  const [query, setQuery] = useState('');
  if (!active) return null;

  const current = unplaced ? unplacedName : unit?.name ?? wholeName(mine);
  const eyebrow = !mine ? 'Vendo' : units.length === 1 ? 'Sua unidade' : 'Suas unidades';
  const face = <>
    {unplaced
      ? <TriangleAlert aria-hidden="true" className="size-4 shrink-0 text-warning" />
      : <MapPin aria-hidden="true" className={cn('size-4 shrink-0', unit ? 'text-primary' : 'text-muted-foreground')} />}
    <span className="grid min-w-0 flex-1">
      <span className="text-[0.625rem] font-semibold uppercase leading-tight tracking-[0.08em] text-muted-foreground">{eyebrow}</span>
      <span className="truncate text-[0.8125rem] font-semibold leading-snug text-forest" data-no-translate={unit ? true : undefined}>{current}</span>
    </span>
  </>;
  const card = cn('m-0 mb-2 flex min-h-11 w-full min-w-0 items-center gap-2.5 rounded-[0.625rem] border border-edge bg-white px-2.5 py-1.5 text-left', className);
  if (mine && units.length <= 1) return <FixedUnit className={card} eyebrow={eyebrow} manageHref={manageHref} unit={unit}>{face}</FixedUnit>;

  return <DropdownMenu modal={false} onOpenChange={open => { if (!open) setQuery(''); }}>
    <DropdownMenuTrigger asChild>
      <button aria-label={`${eyebrow}: ${current}`} title={current} type="button"
        className={cn(card, 'cursor-pointer transition-colors hover:border-edge-strong hover:bg-mist-23 data-[state=open]:border-primary data-[state=open]:bg-accent')}>
        {face}
        <ChevronsUpDown aria-hidden="true" className="size-4 shrink-0 text-muted-foreground" />
      </button>
    </DropdownMenuTrigger>
    <PlaceList manageHref={manageHref} mine={mine} names={{ whole: wholeName(mine), unplaced: unplacedName }} onQuery={setQuery} onSelect={setPlace} people={people}
      place={place} query={query} unplacedCount={unplacedCount} units={units} />
  </DropdownMenu>;
}
