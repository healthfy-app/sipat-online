import { useMemo, useState } from 'react';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import { sorted, useSort } from '@/components/ui/sort';
import { finder } from '@/lib/search';
import { RecordSearch } from './RecordSearch';
import { RecordTable, type RecordColumn } from './RecordTable';

/** With this many lines or fewer everything is in sight, and there is nothing to look for. */
const inSight = 8;

/**
 * The records behind a number, when the page already has them all: looked for, put in order and paged right here.
 * `columns` and `words` are the same from one render to the next.
 */
export function RecordList<Row extends { id: string }, Key extends string>({ label, find, rows, columns, words, start, empty, onOpen }: {
  label: string;
  /** What the search box asks for. */
  find: string;
  rows: readonly Row[];
  columns: readonly RecordColumn<Row, Key>[];
  /** Where in a record the search looks. */
  words: (row: Row) => (string | null | undefined)[];
  /** The column it opens in the order of. */
  start: Key;
  /** What it says when there is no record at all. */
  empty: string;
  onOpen?: (row: Row) => void;
}) {
  const [typed, setTyped] = useState('');
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  const firstOf = (key: Key) => columns.find(column => column.key === key)?.first ?? 'ascending';
  const order = useSort<Key>(start, firstOf(start), firstOf);
  // another order, or another search, is another list: it is read from its first page
  const sort = { ...order, by: (key: Key) => { order.by(key); setPage(0); } };
  const found = useMemo(() => {
    const matches = finder(typed);
    const { by } = columns.find(column => column.key === order.key) ?? columns[0];
    return sorted(rows.filter(row => matches(words(row))), by, order.direction);
  }, [columns, order.direction, order.key, rows, typed, words]);
  const current = Math.min(page, Math.max(0, Math.ceil(found.length / size) - 1));
  return (
    <div className="grid gap-4">
      {rows.length > inSight && <RecordSearch label={find} onChange={value => { setTyped(value); setPage(0); }} value={typed} />}
      <RecordTable columns={columns} empty={rows.length === 0 ? empty : 'Nada encontrado com essa busca.'} label={label} onOpen={onOpen}
        rows={found.slice(current * size, (current + 1) * size)} sort={sort} />
      <Pagination label={`Paginação: ${label}`} onPage={setPage} onSize={setSize} page={current} size={size} total={found.length} />
    </div>
  );
}
