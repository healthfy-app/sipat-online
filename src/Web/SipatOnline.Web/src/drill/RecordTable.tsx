import type { ReactNode } from 'react';
import { SortHead, type Sort, type SortDirection, type SortValue } from '@/components/ui/sort';
import { TableBody, TableCell, TableHeader, TableRow } from '@/components/ui/table';
import { cn } from '@/lib/utils';
import { openRow, rowName } from './openRow';

/** A column of a list of records. */
export interface RecordColumn<Row, Key extends string = string> {
  key: Key;
  label: string;
  /** What it puts a row by; nothing is shown as a dash and comes last. */
  by: (row: Row) => SortValue;
  /** What it shows, when that is not the value itself. */
  show?: (row: Row) => ReactNode;
  /** The direction of the first click on its title. */
  first?: SortDirection;
  className?: string;
}

/**
 * The records a number was made of, one page of them, in the order of a title. The first column is what a record is known
 * by. With `onOpen` a record can be opened: its name does it, and so does the rest of the line under the pointer.
 */
export function RecordTable<Row extends { id: string }, Key extends string>({ label, columns, rows, sort, empty, onOpen }: {
  label: string; columns: readonly RecordColumn<Row, Key>[]; rows: readonly Row[]; sort: Sort<Key>; empty: string; onOpen?: (row: Row) => void;
}) {
  const [known, ...rest] = columns;
  const shown = (column: RecordColumn<Row, Key>, row: Row) => {
    const value = column.by(row);
    return value === null || value === undefined || value === '' ? <span className="text-muted-foreground">—</span> : column.show?.(row) ?? String(value);
  };
  return (
    <div className="overflow-x-auto">
      <table aria-label={label} className="m-0 w-full border-collapse text-sm">
        <TableHeader>
          <TableRow>{columns.map(column => <SortHead className={cn('h-9 px-2.5 first:pl-0 last:pr-0', column.className)} column={column.key} key={column.key} sort={sort}>{column.label}</SortHead>)}</TableRow>
        </TableHeader>
        <TableBody>
          {rows.length === 0 && <tr><td className="py-10 text-center text-sm text-muted-foreground" colSpan={columns.length}>{empty}</td></tr>}
          {rows.map(row => (
            <TableRow className={cn(onOpen && 'cursor-pointer')} key={row.id} onClick={onOpen && (event => openRow(event, () => onOpen(row)))}>
              <TableCell className={cn('px-2.5 py-2.5 pl-0', known.className)}>
                {onOpen ? <button className={rowName} onClick={() => onOpen(row)} type="button">{shown(known, row)}</button> : shown(known, row)}
              </TableCell>
              {rest.map(column => <TableCell className={cn('px-2.5 py-2.5 last:pr-0', column.className)} key={column.key}>{shown(column, row)}</TableCell>)}
            </TableRow>
          ))}
        </TableBody>
      </table>
    </div>
  );
}
