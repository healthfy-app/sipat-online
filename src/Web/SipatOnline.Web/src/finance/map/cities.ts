import { frame, projection } from './brazil';
import { plain as unaccented } from '@/lib/search';

/** A city of the IBGE's list: its seven-digit code, its name, its state and where it is. */
export interface City { code: number; name: string; uf: string; latitude: number; longitude: number }

type Row = [code: number, name: string, uf: string, latitude: number, longitude: number];

let reading: Promise<City[]> | null = null;

/** Every city of Brazil, read once from the app's own files (public/geo/cidades.json) and kept for the visit. */
export function loadCities(): Promise<City[]> {
  reading ??= fetch('/geo/cidades.json')
    .then(response => {
      if (!response.ok) throw new Error('A lista de cidades não pôde ser carregada.');
      return response.json() as Promise<Row[]>;
    })
    .then(rows => rows.map(([code, name, uf, latitude, longitude]) => ({ code, name, uf, latitude, longitude })))
    .catch((failure: unknown) => { reading = null; throw failure; });
  return reading;
}

let readingMarket: Promise<Map<number, { small: number; medium: number }>> | null = null;

/**
 * How many establishments each city has that the NR-5 obliges to keep a CIPA, small and medium: an estimate made by
 * scripts/market-required.mjs from the IBGE's count by city (public/geo/cidades-mercado.json). Read once, when asked.
 */
export function loadCityMarket(): Promise<Map<number, { small: number; medium: number }>> {
  readingMarket ??= fetch('/geo/cidades-mercado.json')
    .then(response => {
      if (!response.ok) throw new Error('O mercado por cidade não pôde ser carregado.');
      return response.json() as Promise<[code: number, small: number, medium: number][]>;
    })
    .then(rows => new Map(rows.map(([code, small, medium]) => [code, { small, medium }])))
    .catch((failure: unknown) => { readingMarket = null; throw failure; });
  return readingMarket;
}

const radians = Math.PI / 180;

/** Where a city falls on the map, in the frame the states are drawn in: the same Mercator the outlines were made with. */
export function place(city: Pick<City, 'latitude' | 'longitude'>): { x: number; y: number } {
  return {
    x: projection.tx + projection.k * city.longitude * radians,
    y: projection.ty - projection.k * Math.log(Math.tan(Math.PI / 4 + (city.latitude * radians) / 2)),
  };
}

/** A name as a search compares it: no accents, no capitals. */
export const plain = (text: string) => unaccented(text).trim();

/** The cities a search finds, the ones that start with what was typed first. "campinas sp" narrows by state. */
export function searchCities(cities: City[], text: string, limit = 8): City[] {
  const words = plain(text).split(/[\s,/-]+/).filter(Boolean);
  if (words.length === 0) return [];
  const last = words.at(-1) ?? '';
  const state = words.length > 1 && last.length === 2 && cities.some(city => city.uf.toLowerCase() === last) ? last : null;
  const name = (state ? words.slice(0, -1) : words).join(' ');
  const found = cities.filter(city => (!state || city.uf.toLowerCase() === state) && plain(city.name).includes(name));
  const starts = (city: City) => (plain(city.name).startsWith(name) ? 0 : 1);
  return found.sort((a, b) => starts(a) - starts(b) || a.name.length - b.name.length || a.name.localeCompare(b.name, 'pt-BR')).slice(0, limit);
}

/** The whole of Brazil, as a view of the map, with room at the edges for the mark of a city on the coast. */
export const wholeView: View = [-0.045 * frame.width, -0.045 * frame.height, 1.09 * frame.width, 1.09 * frame.height];

/** What the map shows: a rectangle of the frame, left, top, width and height. */
export type View = [x: number, y: number, width: number, height: number];

/** How far in the map goes by hand: some seventy kilometres from side to side, a city and its neighbours. */
export const closest = 64;
/** How far in it goes by itself: a state never fills more than this many times the size it has in the whole country. */
const deepest = 14;
/** The air left around a state, as a share of its own size. */
const air = 0.14;

/** The view that frames a state: its box with air around it, in the shape of the frame, and never deeper than the limit. */
export function viewOf(box: readonly [number, number, number, number], limit = deepest): View {
  const [x0, y0, x1, y1] = box;
  const shape = frame.width / frame.height;
  let width = (x1 - x0) * (1 + air * 2);
  let height = (y1 - y0) * (1 + air * 2);
  if (width / height > shape) height = width / shape; else width = height * shape;
  width = Math.max(width, frame.width / limit);
  height = width / shape;
  return [(x0 + x1) / 2 - width / 2, (y0 + y1) / 2 - height / 2, width, height];
}
