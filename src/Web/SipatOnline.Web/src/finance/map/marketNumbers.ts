import type { Tone } from './BrazilMap';
import { market } from './market';
import { population } from './population';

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
/** How many establishments have to hold a SIPAT for every hundred thousand who live in the state. */
export const perHundredThousand = (uf: string) => (sizeOf(uf).obliged / (population[uf] ?? Infinity)) * 100_000;
// the market is painted by rank, a quarter of the states in each step, and by who lives there: by the count alone a
// state would be dark only for being large
export const marketTone = new Map(Object.keys(market).sort((a, b) => perHundredThousand(a) - perHundredThousand(b)).map((uf, index, list) => [uf, (1 + Math.floor((index / list.length) * 4)) as Tone]));

export const marketSizes = { small: 'Pequena · 20 a 99 pessoas', medium: 'Média · 100 a 499 pessoas', unknown: 'Porte a confirmar' };
