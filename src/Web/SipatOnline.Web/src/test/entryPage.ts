import type { EntryPage, EntryRow, listEntries } from '@/api';
import { byPlace, type EntryPlace } from '@/entries/entryStatus';
import { finder } from '@/lib/search';

const placesOf = { Pending: ['deciding', 'owing'], Settled: ['settled'], Closed: ['closed'] } satisfies Record<string, EntryPlace[]>;

/** The numbers of the top as the server counts them: what is owed is of who already came in. */
function numbersOf(places: Record<EntryPlace, EntryRow[]>) {
  const ready = places.deciding.filter(row => row.companyId !== null || row.paidAfterBlocked).length;
  const inside = places.owing.filter(row => row.companyId !== null);
  const sum = (rows: EntryRow[]) => ({ count: rows.length, value: rows.reduce((total, row) => total + row.value, 0) });
  return {
    ready, unready: places.deciding.length - ready, settled: places.settled.length,
    due: sum(inside.filter(row => !row.overdue)), late: sum(inside.filter(row => row.overdue)),
  };
}

/** The page the server would answer with these entries, in the order they are given, for the tests. */
export function entryPageOf(rows: EntryRow[], { offset, limit, group, search, companyId }: Parameters<typeof listEntries>[0]): EntryPage {
  const isFound = finder(search ?? '');
  const searched = rows.filter(row => isFound([row.company, row.key, row.name, row.email, row.number], [row.cnpj, row.phone]));
  const found = byPlace(searched);
  const listed = (group ? placesOf[group].flatMap(place => found[place]) : searched).filter(row => !companyId || row.companyId === companyId);
  return {
    chatAddress: 'https://chat.test', items: listed.slice(offset, offset + limit), offset, limit, totalCount: listed.length,
    counts: { deciding: found.deciding.length, owing: found.owing.length, settled: found.settled.length, closed: found.closed.length },
    numbers: numbersOf(byPlace(rows)),
  };
}
