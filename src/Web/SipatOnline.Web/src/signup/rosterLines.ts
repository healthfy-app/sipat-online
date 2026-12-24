import type { SignupRosterResult, SignupRosterRow } from '@/api';
import { plain } from '@/lib/search';
import { ROSTER_CHUNK } from './rosterText';

/** Up to here the people are shown in fields, to be read and put right one by one; more than this is a sheet. */
export const MOST_LINES = 50;

export interface Line { key: number; registration: string; name: string; unit: string; sector: string; error: string }
let drawn = 0;
export const blank = (): Line => ({ key: ++drawn, registration: '', name: '', unit: '', sector: '', error: '' });
export const isBlank = (line: Line) => !line.registration.trim() && !line.name.trim() && !line.unit && !line.sector;
/** There is always an empty line at the end, for the next person. */
export const withRoom = (lines: Line[]): Line[] => (lines.length < MOST_LINES && (lines.length === 0 || !isBlank(lines[lines.length - 1])) ? [...lines, blank()] : lines);

/** The lines filled in, as the server takes them: each known by its place among them. */
export const rowsOf = (filled: Line[]) => filled.map((line, index): SignupRosterRow => ({
  row: index + 1, name: line.name.trim(), registration: line.registration.trim(), ...(line.unit ? { unit: line.unit } : {}), ...(line.sector ? { sector: line.sector } : {}),
}));

/** The unit or the sector as it is registered, however it was written; what is not registered stays as it came, for the server to say so. */
export const asRegistered = (items: { name: string }[], written: string | undefined) => (written ? items.find(item => plain(item.name.trim()) === plain(written.trim()))?.name ?? written : '');

export const sum = (total: SignupRosterResult | null, part: SignupRosterResult): SignupRosterResult => (total === null ? part : {
  added: total.added + part.added, updated: total.updated + part.updated, unchanged: total.unchanged + part.unchanged, alreadyIn: total.alreadyIn + part.alreadyIn, refused: [...total.refused, ...part.refused],
});
export const chunks = (rows: SignupRosterRow[]) => Array.from({ length: Math.ceil(rows.length / ROSTER_CHUNK) }, (_, index) => rows.slice(index * ROSTER_CHUNK, (index + 1) * ROSTER_CHUNK));
/** What the list does, in words, without what it does not do. */
export const counts = (result: SignupRosterResult) => ([
  [result.added, 'nova', 'novas'], [result.updated, 'atualizada', 'atualizadas'], [result.unchanged, 'sem mudança', 'sem mudança'],
  [result.alreadyIn, 'já tem acesso', 'já têm acesso'], [result.refused.length, 'recusada', 'recusadas'],
] as [number, string, string][]).filter(([count]) => count > 0).map(([count, one, many]): [number, string] => [count, count === 1 ? one : many]);
