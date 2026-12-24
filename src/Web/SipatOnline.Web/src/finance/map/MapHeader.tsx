import { ArrowLeft } from 'lucide-react';
import type { MarketFilter } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import type { MapState } from './brazil';
import { FilterResult, isFiltering } from './MarketFilters';

/** What the states are painted by: where the clients are, or how many establishments could hold a SIPAT. */
export type Layer = 'clientes' | 'mercado';
const layers: Record<Layer, string> = { clientes: 'Clientes', mercado: 'Mercado' };

/** The head of the map: the way back to the country, what is on screen and which of the two layers. */
export function MapHeader({ state, layer, filter, found, hint, onBack, onFilter, onLayer }: {
  state: MapState | null; layer: Layer; filter: MarketFilter; found: number; hint: string; onBack: () => void;
  onFilter: (change: (now: MarketFilter) => MarketFilter) => void; onLayer: (layer: Layer) => void;
}) {
  const atMarket = layer === 'mercado';
  return (
    <div className="flex min-h-9 flex-wrap items-center gap-x-3 gap-y-2">
      {state && <Button aria-label="Voltar ao Brasil" onClick={onBack} size="icon" title="Voltar ao Brasil" variant="outline"><ArrowLeft aria-hidden="true" /></Button>}
      <div className="grid min-w-0 flex-[1_1_13rem]">
        <h2 className="m-0 truncate text-base font-semibold" id="map-title">{state ? state.name : 'Brasil'}</h2>
        {atMarket && isFiltering(filter) ? <FilterResult filter={filter} found={found} onChange={onFilter} /> : <p className="m-0 text-xs text-muted-foreground">
          {hint}
        </p>}
      </div>
      <div aria-label="O que o mapa mostra" className="flex rounded-md bg-muted p-0.5" role="group">
        {(Object.keys(layers) as Layer[]).map(key => <button aria-pressed={layer === key} className={cn('cursor-pointer rounded-[5px] border-0 bg-transparent px-3 py-1 text-[0.8125rem] font-medium text-muted-foreground transition-colors duration-150 hover:text-foreground',
          layer === key && 'bg-card text-foreground shadow-card')} key={key} onClick={() => onLayer(key)} type="button">{layers[key]}</button>)}
      </div>
    </div>
  );
}
