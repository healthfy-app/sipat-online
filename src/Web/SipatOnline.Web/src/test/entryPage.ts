import type { EntryFigure, EntryPage, EntryRow, listEntries } from '@/api';
import { byPlace, type EntryPlace } from '@/entries/entryStatus';
import { finder } from '@/lib/search';

const placesOf = { Pending: ['deciding', 'owing'], Settled: ['settled'], Closed: ['closed'] } satisfies Record<string, EntryPlace[]>;

/** The rows each number of the top counts, as the server does: what is owed is of who already came in. */
function figuresOf(places: Record<EntryPlace, EntryRow[]>): Record<EntryFigure, EntryRow[]> {
  const inside = places.owing.filter(row => row.companyId !== null);
  return {
    Ready: places.deciding.filter(row => row.companyId !== null || row.paidAfterBlocked),
    Due: inside.filter(row => !row.overdue), Late: inside.filter(row => row.overdue),
  };
}

function numbersOf(places: Record<EntryPlace, EntryRow[]>) {
  const { Ready, Due, Late } = figuresOf(places);
  const sum = (rows: EntryRow[]) => ({ count: rows.length, value: rows.reduce((total, row) => total + row.value, 0) });
  return { ready: Ready.length, unready: places.deciding.length - Ready.length, settled: places.settled.length, due: sum(Due), late: sum(Late) };
}

/** The page the server would answer with these entries, in the order they are given, for the tests. */
export function entryPageOf(rows: EntryRow[], { offset, limit, group, search, companyId, figure }: Parameters<typeof listEntries>[0]): EntryPage {
  const isFound = finder(search ?? '');
  const searched = rows.filter(row => isFound([row.company, row.key, row.name, row.email, row.number], [row.cnpj, row.phone]));
  const found = byPlace(searched);
  const listed = (figure ? figuresOf(found)[figure] : group ? placesOf[group].flatMap(place => found[place]) : searched).filter(row => !companyId || row.companyId === companyId);
  return {
    chatAddress: 'https://chat.test', items: listed.slice(offset, offset + limit), offset, limit, totalCount: listed.length,
    counts: { deciding: found.deciding.length, owing: found.owing.length, settled: found.settled.length, closed: found.closed.length },
    numbers: numbersOf(byPlace(rows)),
  };
}
