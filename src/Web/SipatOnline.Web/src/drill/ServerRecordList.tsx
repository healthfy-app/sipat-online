import { useCallback, useState } from 'react';
import type { Part, PartAsked } from '@/api';
import { ErrorNote } from '@/components/ui/note';
import { Pagination } from '@/components/ui/pagination';
import { useSort } from '@/components/ui/sort';
import { sayError } from '@/lib/errorMessage';
import { useDebounced } from '@/lib/useDebounced';
import { useServerPage } from '@/lib/useServerPage';
import { whileBehind } from '@/ui/motion';
import { Arriving } from './Arriving';
import { RecordSearch, worthSearching } from './RecordSearch';
import { RecordTable, type RecordColumn } from './RecordTable';

/**
 * The records behind a number that only the server has: it looks for them, puts them in order and gives a page at a time.
 * `read` says which list it is; `read` and `columns` are the same from one render to the next.
 */
export function ServerRecordList<Row extends { id: string }, Key extends string>({ label, find, read, columns, start, empty, onOpen, opens }: {
  label: string;
  /** What the search box asks for. */
  find: string;
  read: (part: PartAsked) => Promise<Part<Row>>;
  columns: readonly RecordColumn<Row, Key>[];
  /** The column it opens in the order of. */
  start: Key;
  /** What it says when there is no record at all. */
  empty: string;
  onOpen?: (row: Row) => void;
  opens?: (row: Row) => boolean;
}) {
  const [typed, setTyped] = useState('');
  const [searchable, setSearchable] = useState(false);
  const search = useDebounced(typed.trim());
  const firstOf = (key: Key) => columns.find(column => column.key === key)?.first ?? 'ascending';
  const sort = useSort<Key>(start, firstOf(start), firstOf);
  const descending = sort.direction === 'descending';
  const ask = useCallback(async (stretch: { offset: number; limit: number }) => {
    const part = await read({ ...stretch, search, sort: sort.key, descending });
    // once there is something to look for the box stays, however few a search leaves
    if (worthSearching(part.totalCount)) setSearchable(true);
    return part;
  }, [descending, read, search, sort.key]);
  const { answer, behind, down, busy, page, setPage, size, setSize, load } = useServerPage(ask, sayError);
  if (!answer) return <Arriving down={down} load={load}>Carregando...</Arriving>;
  return (
    <div className="grid gap-4">
      {searchable && <RecordSearch label={find} onChange={setTyped} value={typed} />}
      <ErrorNote retry={load}>{down}</ErrorNote>
      <div aria-busy={behind} className={whileBehind(behind)}>
        <RecordTable columns={columns} empty={typed ? 'Nada encontrado com essa busca.' : empty} label={label} onOpen={onOpen} opens={opens} rows={answer.items} sort={sort} />
      </div>
      <Pagination busy={busy} label={`Paginação: ${label}`} onPage={setPage} onSize={setSize} page={page} size={size} total={answer.totalCount} />
    </div>
  );
}
