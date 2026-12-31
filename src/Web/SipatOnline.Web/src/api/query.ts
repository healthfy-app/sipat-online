import { requestJson } from './http';

type Said = string | number | boolean | null | undefined;
type Asked = Record<string, Said | readonly string[]>;

/** What is asked, as the end of an address; what was not said is left out, and a list is said once for each of its items. */
export const queryString = (query: Asked) => {
  const text = Object.entries(query).flatMap(([key, value]) => (Array.isArray(value) ? value as readonly string[] : [value as Said]).map(item => [key, item] as const))
    .filter(([, value]) => value !== null && value !== undefined && value !== '')
    .map(([key, value]) => `${key}=${encodeURIComponent(String(value))}`).join('&');
  return text ? `?${text}` : '';
};

/** A list the server gives a page at a time: one stretch of it, and how many there are in all. */
export interface Part<Row> { items: Row[]; totalCount: number }

/** What is asked of such a list, in the words of its address: the stretch, what is looked for and the order. */
export interface PartAsked { offset: number; limit: number; search?: string; sort?: string; descending?: boolean }

/** Reads a stretch of such a list, each line with what tells it from the others. `init`: what is asked in the body, when it does not fit in an address. */
export async function readPart<Row extends object>(path: string, asked: Asked, idOf: (row: Row) => string, init?: RequestInit): Promise<Part<Row & { id: string }>> {
  const part = await requestJson<Part<Row>>(`${path}${queryString(asked)}`, init);
  return { ...part, items: part.items.map(row => ({ ...row, id: idOf(row) })) };
}
