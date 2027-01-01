import { brasiliaShortMoment, whole } from '@/lib/format';
import type { RecordColumn } from './RecordTable';

/** When it was, in Brasília; the latest first. */
export const whenColumn = <Row, Key extends string>(key: Key, label: string, of: (row: Row) => string, className?: string): RecordColumn<Row, Key> => ({
  key, label, by: row => Date.parse(of(row)), show: row => brasiliaShortMoment(of(row)), first: 'descending', className: `whitespace-nowrap text-right tabular-nums ${className ?? ''}`,
});

/** How many there are; the most first. */
export const countColumn = <Row, Key extends string>(key: Key, label: string, of: (row: Row) => number): RecordColumn<Row, Key> => ({
  key, label, by: of, show: row => whole(of(row)), first: 'descending', className: 'text-right tabular-nums',
});
