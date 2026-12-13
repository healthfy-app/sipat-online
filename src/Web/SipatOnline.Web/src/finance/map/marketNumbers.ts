import type { Tone } from './BrazilMap';
import { market, marketYear } from './market';

const none = { small: 0, medium: 0, obliged: { small: 0, medium: 0 }, top: [] };
/** A state's market: every small and medium establishment, and the ones the NR-5 obliges to keep a CIPA. */
export const sizeOf = (uf: string) => {
  const { small, medium, obliged, top } = market[uf] ?? none;
  return { small, medium, all: small + medium, obligedSmall: obliged.small, obligedMedium: obliged.medium, obliged: obliged.small + obliged.medium, top };
};
export const country = Object.keys(market).reduce((sum, uf) => {
  const size = sizeOf(uf);
  return { ...sum, small: sum.small + size.small, medium: sum.medium + size.medium, all: sum.all + size.all, obligedSmall: sum.obligedSmall + size.obligedSmall, obligedMedium: sum.obligedMedium + size.obligedMedium, obliged: sum.obliged + size.obliged };
}, sizeOf(''));
// the market is painted by rank, a quarter of the states in each step: by size São Paulo alone would leave every other state pale
export const marketTone = new Map(Object.keys(market).sort((a, b) => sizeOf(a).obliged - sizeOf(b).obliged).map((uf, index, list) => [uf, (1 + Math.floor((index / list.length) * 4)) as Tone]));
export const share = (part: number, all: number) => (all === 0 ? '0%' : `${Math.round((part / all) * 100)}%`);
export const source = `IBGE, CEMPRE ${marketYear}, tabela 9529; NR-5, Quadro I; NR-4, Quadro I`;
/** How many cities of the whole country the map draws: more than this and the discs hide the states. */
export const citiesOnCountry = 250;
