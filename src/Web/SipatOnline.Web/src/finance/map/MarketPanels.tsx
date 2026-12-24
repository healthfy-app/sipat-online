import { cn } from '@/lib/utils';
import type { CitySpot } from './BrazilMap';
import { country, sizeOf } from './marketNumbers';
import { whole } from '@/lib/format';

const box = 'rounded-lg bg-card p-5 shadow-card';
const heading = 'm-0 text-base font-semibold';
const line = 'flex min-h-0 w-full cursor-pointer items-center gap-3 rounded-md border-0 bg-transparent px-2 py-1 text-left text-sm transition-colors duration-150 hover:bg-muted';

/** The size of the market of the country or of the state that is open, in three numbers. */
export function MarketSummary({ state, clients }: { state: { uf: string; name: string } | null; clients: number }) {
  const size = state ? sizeOf(state.uf) : country;
  const parts = [['Pequenas', size.obligedSmall, '20 a 99 pessoas'], ['Médias', size.obligedMedium, '100 a 499 pessoas'], ['Já são clientes', clients, 'no mapa']] as const;
  return <section aria-labelledby="map-market" className={cn('grid gap-3', box)}>
    <div>
      <h2 className={heading} id="map-market">{state ? `Mercado em ${state.name}` : 'Mercado no Brasil'}</h2>
      <p className="m-0 mt-1 flex flex-wrap items-baseline gap-x-2 text-sm"><strong className="text-3xl font-semibold tabular-nums">{whole(size.obliged)}</strong>empresas precisam fazer SIPAT</p>
    </div>
    <dl className="m-0 grid grid-cols-3 gap-x-4">
      {parts.map(([label, value, hint]) => <div className="grid content-start gap-0.5" key={label}>
        <dt className="text-xs text-muted-foreground">{label}</dt>
        <dd className="m-0 text-xl font-semibold tabular-nums">{whole(value)}</dd>
        <dd className="m-0 text-xs text-muted-foreground">{hint}</dd>
      </div>)}
    </dl>
    {size.top.length > 0 && <p className="m-0 text-xs leading-relaxed">
      <span className="text-muted-foreground">Onde mais há: </span>{size.top.map(item => `${item.name} (${whole(item.count)})`).join(' · ')}
    </p>}
  </section>;
}

/** Every state with its market and its clients, the largest first, in columns so the whole country fits without rolling. */
export function StatesByMarket({ rows, onOpen }: { rows: { uf: string; name: string; obliged: number; count: number }[]; onOpen: (uf: string) => void }) {
  return <section aria-labelledby="map-ranking" className={cn('grid gap-3', box)}>
    <div className="flex flex-wrap items-baseline gap-x-3">
      <h2 className={heading} id="map-ranking">Estados por mercado</h2>
      <p className="m-0 text-xs text-muted-foreground">Empresas que precisam fazer SIPAT e, em verde, quantas já são clientes</p>
    </div>
    <ol className="m-0 list-none gap-x-8 p-0 sm:columns-2 lg:columns-3">
      {rows.map((item, index) => <li className="break-inside-avoid" key={item.uf}>
        <button className={line} onClick={() => onOpen(item.uf)} type="button">
          <span className="w-5 text-right text-xs tabular-nums text-muted-foreground">{index + 1}</span>
          <span className="min-w-0 flex-1 truncate font-medium">{item.name}</span>
          {item.count > 0 && <span aria-label={item.count === 1 ? '1 cliente' : `${item.count} clientes`} className="grid h-5 min-w-5 place-items-center rounded-full bg-primary px-1.5 text-xs font-semibold tabular-nums text-primary-foreground">{item.count}</span>}
          <span className="w-14 text-right tabular-nums">{whole(item.obliged)}</span>
        </button>
      </li>)}
    </ol>
  </section>;
}

/** The cities of a state with the largest market, or, with one of them open, the size of that one. */
export function CitiesByMarket({ state, city, cities, onChoose }: {
  state: string; city: { name: string; small: number; medium: number } | null; cities: CitySpot[]; onChoose: (code: number) => void;
}) {
  if (city) return <section aria-labelledby="map-city-market" className={cn('grid content-start gap-1', box)}>
    <h2 className={heading} id="map-city-market">Mercado de <span data-no-translate>{city.name}</span></h2>
    <p className="m-0 text-sm">Cerca de <strong className="font-semibold">{whole(city.small + city.medium)}</strong> empresas precisam fazer SIPAT: {whole(city.small)} pequenas e {whole(city.medium)} médias.</p>
    <p className="m-0 text-xs text-muted-foreground">Estimativa com dados do IBGE.</p>
  </section>;
  return <section aria-labelledby="map-top-cities" className={cn('grid content-start gap-2', box)}>
    <h2 className={heading} id="map-top-cities">Cidades com mais mercado em {state}</h2>
    <ul className="m-0 grid list-none p-0">
      {cities.map(item => <li key={item.code}>
        <button className={line} onClick={() => onChoose(item.code)} type="button">
          <span className="w-36 truncate font-medium" data-no-translate>{item.name}</span>
          <span aria-hidden="true" className="h-1.5 flex-1 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary" style={{ width: `${Math.max(4, (item.count / cities[0].count) * 100)}%` }} /></span>
          <span className="w-12 text-right font-semibold tabular-nums">{whole(item.count)}</span>
        </button>
      </li>)}
    </ul>
  </section>;
}
