import { plural, whole } from '@/lib/format';
import type { Tone } from './BrazilMap';
import { states, type MapState } from './brazil';
import type { City } from './cities';
import { marketTone, perHundredThousand, sizeOf } from './marketNumbers';
import type { useMapPlaces } from './useMapPlaces';

const companiesText = (count: number) => plural(count, 'empresa', 'empresas');

/** What the screen shows of the state and the city chosen: the lists beside and below the map. */
export function viewOf({ byCode, placed, discs, perState, onMap }: ReturnType<typeof useMapPlaces>, { cities, cityMarket, focus, chosen }: {
  cities: City[]; cityMarket: Map<number, { small: number; medium: number }> | null; focus: string | null; chosen: number | null;
}) {
  const state = focus ? states.find(item => item.uf === focus) ?? null : null;
  const ranked = states.map(item => ({ ...item, count: perState.get(item.uf) ?? 0 })).filter(item => item.count > 0).sort((a, b) => b.count - a.count || a.name.localeCompare(b.name, 'pt-BR'));
  const most = ranked[0]?.count ?? 1;
  const byMarket = states.map(item => ({ ...item, ...sizeOf(item.uf), count: perState.get(item.uf) ?? 0 })).sort((a, b) => b.obliged - a.obliged);
  const clients = state ? perState.get(state.uf) ?? 0 : onMap;
  const here = placed.filter(item => item.city.uf === focus && (chosen === null || item.city.code === chosen))
    .sort((a, b) => a.city.name.localeCompare(b.city.name, 'pt-BR') || a.company.name.localeCompare(b.company.name, 'pt-BR'));
  // a state's cities share the first two digits of their codes
  const stateCode = focus ? Math.floor((cities.find(city => city.uf === focus)?.code ?? 0) / 100_000) || null : null;
  const chosenCity = chosen ? byCode.get(chosen) ?? null : null;
  const chosenMarket = chosen ? cityMarket?.get(chosen) ?? null : null;
  const topCities = focus ? discs.filter(disc => disc.uf === focus).slice(0, 8) : [];

  return { state, ranked, most, byMarket, clients, here, stateCode, chosenCity, chosenMarket, topCities };
}

/** The colour of each state: by its market, or by how many clients it has beside the strongest one. */
export const toneFor = (atMarket: boolean, perState: Map<string, number>, most: number) => (uf: string): Tone => {
  if (atMarket) return marketTone.get(uf) ?? 0;
  const count = perState.get(uf) ?? 0;
  return count === 0 ? 0 : count / most > 0.66 ? 4 : count / most > 0.33 ? 3 : 2;
};

/** What a state says of itself on the map. */
export const describeFor = (atMarket: boolean, perState: Map<string, number>) => (item: MapState) => atMarket
  ? `${item.name}: ${whole(sizeOf(item.uf).obliged)} empresas precisam fazer SIPAT, ${whole(Math.round(perHundredThousand(item.uf)))} a cada 100 mil habitantes; ${companiesText(perState.get(item.uf) ?? 0)} já clientes`
  : `${item.name}: ${(perState.get(item.uf) ?? 0) === 0 ? 'nenhuma empresa' : companiesText(perState.get(item.uf) ?? 0)}`;

/** The line under the title of the map: what to do on it, or how many companies it is showing. */
export function mapHint({ atMarket, state, onMap, cityCount, stateCount, perState }: {
  atMarket: boolean; state: MapState | null; onMap: number; cityCount: number; stateCount: number; perState: Map<string, number>;
}) {
  if (atMarket) return state ? 'Clique em uma bola para aproximar ou ver a cidade' : 'Clique em um estado ou em uma bola para aproximar';
  if (state) return `${companiesText(perState.get(state.uf) ?? 0)} neste estado`;
  return onMap === 0 ? 'Nenhuma empresa no mapa ainda' : `${companiesText(onMap)} em ${plural(cityCount, 'cidade', 'cidades')}, ${plural(stateCount, 'estado', 'estados')}`;
}
