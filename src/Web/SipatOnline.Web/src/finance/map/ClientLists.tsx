import type { ReactNode } from 'react';
import type { PlatformCompanyOverview, UnitPlace } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import { cn } from '@/lib/utils';
import type { MapState } from './brazil';
import type { City } from './cities';
import type { ClientPlace } from './places';

type Row = (company: PlatformCompanyOverview, unit: UnitPlace | null, city: City | null) => ReactNode;

/** The clients of the state open, or of the city chosen in it. */
export function ClientsHere({ state, city, places, row, onWholeState }: {
  state: MapState; city: City | null; places: ClientPlace[]; row: Row; onWholeState: () => void;
}) {
  return <section aria-labelledby="map-here" className="grid gap-1 rounded-lg bg-card p-5 shadow-card">
    <div className="flex flex-wrap items-center gap-2">
      <h2 className="m-0 flex-1 text-base font-semibold" id="map-here">{city ? `Clientes em ${city.name}, ${city.uf}` : `Clientes em ${state.name}`}</h2>
      {city && <Button onClick={onWholeState} size="sm" variant="outline">Ver o estado todo</Button>}
    </div>
    {places.length > 0
      ? <ul className="m-0 list-none divide-y divide-border p-0">{places.map(item => row(item.company, item.unit, item.city))}</ul>
      : <p className="m-0 py-3 text-sm text-muted-foreground">Nenhuma empresa aqui ainda.</p>}
  </section>;
}

/** The states with clients, the strongest first. */
export function ClientsByState({ ranked, most, onOpen }: { ranked: (MapState & { count: number })[]; most: number; onOpen: (uf: string) => void }) {
  return <section aria-labelledby="map-states" className="grid gap-3 rounded-lg bg-card p-5 shadow-card">
    <h2 className="m-0 text-base font-semibold" id="map-states">Por estado</h2>
    {ranked.length > 0
      ? <ul className="m-0 grid list-none gap-1 p-0">
        {ranked.map(item => <li key={item.uf}>
          <button className="grid w-full cursor-pointer grid-cols-[minmax(0,9rem)_minmax(0,1fr)_auto] items-center gap-3 rounded-md border-0 bg-transparent px-2 py-1.5 text-left text-sm transition-colors duration-150 hover:bg-muted"
            onClick={() => onOpen(item.uf)} type="button">
            <span className="truncate font-medium">{item.name}</span>
            <span aria-hidden="true" className="h-1.5 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary" style={{ width: `${Math.max(6, (item.count / most) * 100)}%` }} /></span>
            <span className="font-semibold tabular-nums">{item.count}</span>
          </button>
        </li>)}
      </ul>
      : <EmptyState description="Diga a cidade de cada empresa na lista abaixo e ela aparece no mapa." title="Nenhuma empresa no mapa" />}
  </section>;
}

/** The companies nobody said the city of. */
export function WithoutCity({ companies, row }: { companies: PlatformCompanyOverview[]; row: Row }) {
  return <section aria-labelledby="map-missing" className="grid gap-1 rounded-lg bg-card p-5 shadow-card">
    <h2 className="m-0 flex items-center gap-2 text-base font-semibold" id="map-missing">Sem cidade<Badge variant="outline">{companies.length}</Badge></h2>
    <p className="m-0 text-xs text-muted-foreground">Estas empresas ainda não estão no mapa.</p>
    <ul className={cn('m-0 list-none divide-y divide-border p-0', companies.length > 8 && 'max-h-[26rem] overflow-y-auto pr-1')}>{companies.map(company => row(company, null, null))}</ul>
  </section>;
}
