import { ArrowDown, ArrowUp, ArrowUpDown } from 'lucide-react';
import { useState } from 'react';
import { TableHead } from '@/components/ui/table';

export type SortDirection = 'ascending' | 'descending';

export interface Sort<Key extends string> { key: Key; direction: SortDirection; by: (key: Key) => void }

/** The order of a table. A click on another column starts by its `first` direction; on the same one, it turns around. */
export function useSort<Key extends string>(start: Key, direction: SortDirection = 'ascending', first: (key: Key) => SortDirection = () => 'ascending'): Sort<Key> {
  const [order, setOrder] = useState({ key: start, direction });
  return {
    ...order,
    by: key => setOrder(current => ({
      key,
      direction: current.key !== key ? first(key) : current.direction === 'ascending' ? 'descending' : 'ascending',
    })),
  };
}

/** The title of a column that puts the table in its order when clicked, with the arrow of the order it is in. */
export function SortHead<Key extends string>({ children, column, sort, className }: { children: string; column: Key; sort: Sort<Key>; className?: string }) {
  const Arrow = sort.key !== column ? ArrowUpDown : sort.direction === 'ascending' ? ArrowUp : ArrowDown;
  return (
    <TableHead aria-sort={sort.key === column ? sort.direction : 'none'} className={className} scope="col">
      <button
        className="m-0 inline-flex min-h-0 cursor-pointer items-center gap-1 rounded-sm border-0 bg-transparent p-0 uppercase [color:inherit] [font:inherit] [letter-spacing:inherit] hover:text-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
        onClick={() => sort.by(column)}
        type="button"
      >
        {children}
        <Arrow aria-hidden="true" className={sort.key === column ? 'size-3 text-foreground' : 'size-3 opacity-50'} />
      </button>
    </TableHead>
  );
}

/** What a column puts a row by. Nothing (null, undefined or an empty text) is shown as a dash and comes last in both directions. */
export type SortValue = string | number | boolean | null | undefined;

const byText = new Intl.Collator('pt-BR', { sensitivity: 'base', numeric: true });

/**
 * A copy of the rows in the order of one column. Rows with the same value keep the order they came in, so the list's own
 * order (by name, by what needs attention) goes on deciding the draws.
 */
export function sorted<Row>(rows: readonly Row[], value: (row: Row) => SortValue, direction: SortDirection): Row[] {
  const sign = direction === 'ascending' ? 1 : -1;
  return rows
    .map(row => { const key = value(row); return { row, key: key === undefined || key === '' ? null : key }; })
    .sort((left, right) => {
      const [a, b] = [left.key, right.key];
      if (a === null || b === null) return a === b ? 0 : a === null ? 1 : -1;
      return sign * (typeof a === 'string' ? byText.compare(a, String(b)) : Number(a) - Number(b));
    })
    .map(item => item.row);
}
