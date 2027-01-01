import type { ReactNode } from 'react';
import { SortHead, type Sort, type SortDirection, type SortValue } from '@/components/ui/sort';
import { TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { cn } from '@/lib/utils';
import { openRow, rowName } from './openRow';

/** A column of a list of records. */
export interface RecordColumn<Row, Key extends string = string> {
  key: Key;
  label: string;
  /** What it puts a row by; nothing comes last. */
  by: (row: Row) => SortValue;
  /** What it shows, when that is not the value itself. */
  show?: (row: Row) => ReactNode;
  /** What it says of a row that has nothing there, when a dash does not say it all. */
  missing?: string;
  /** The direction of the first click on its title. */
  first?: SortDirection;
  /** The list is never put in the order of it: its title is only a title. */
  fixed?: boolean;
  className?: string;
}

/**
 * The records a number was made of, one page of them, in the order of a title. The first column is what a record is known
 * by. With `onOpen` a record can be opened: its name does it, and so does the rest of the line under the pointer. `opens`
 * leaves out the ones with nothing to show.
 */
export function RecordTable<Row extends { id: string }, Key extends string>({ label, columns, rows, sort, empty, onOpen, opens = () => true }: {
  label: string; columns: readonly RecordColumn<Row, Key>[]; rows: readonly Row[]; sort: Sort<Key>; empty: string; onOpen?: (row: Row) => void; opens?: (row: Row) => boolean;
}) {
  const [known, ...rest] = columns;
  const shown = (column: RecordColumn<Row, Key>, row: Row) => {
    const value = column.by(row);
    return value === null || value === undefined || value === '' ? <span className="text-muted-foreground">{column.missing ?? '—'}</span> : column.show?.(row) ?? String(value);
  };
  return (
    <div className="overflow-x-auto">
      <table aria-label={label} className="m-0 w-full border-collapse text-sm">
        <TableHeader>
          <TableRow>{columns.map(({ key, label: title, fixed, className }) => {
            const frame = cn('h-9 px-2.5 first:pl-0 last:pr-0', className);
            return fixed ? <TableHead className={frame} key={key} scope="col">{title}</TableHead> : <SortHead className={frame} column={key} key={key} sort={sort}>{title}</SortHead>;
          })}</TableRow>
        </TableHeader>
        <TableBody>
          {rows.length === 0 && <tr><td className="py-10 text-center text-sm text-muted-foreground" colSpan={columns.length}>{empty}</td></tr>}
          {rows.map(row => {
            const open = onOpen && opens(row) ? () => onOpen(row) : undefined;
            return (
              <TableRow className={cn(open && 'cursor-pointer')} key={row.id} onClick={open && (event => openRow(event, open))}>
                <TableCell className={cn('px-2.5 py-2.5 pl-0', known.className)}>
                  {open ? <button className={rowName} onClick={open} type="button">{shown(known, row)}</button> : shown(known, row)}
                </TableCell>
                {rest.map(column => <TableCell className={cn('px-2.5 py-2.5 last:pr-0', column.className)} key={column.key}>{shown(column, row)}</TableCell>)}
              </TableRow>
            );
          })}
        </TableBody>
      </table>
    </div>
  );
}
