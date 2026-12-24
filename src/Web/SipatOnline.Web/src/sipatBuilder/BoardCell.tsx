import type { CSSProperties, ReactNode } from 'react';
import { cn } from '@/lib/utils';
import { columnArrival, phoneCell } from './boardCells';

/** `order` puts the cell back under its own day when the phone stacks the days one below the other. */
export default function BoardCell({ children, index, order, row }: { children: ReactNode; index: number; order: number; row: number }) {
  return <div className={cn(columnArrival, 'min-w-0 border-r border-b border-border p-1.5 min-[761px]:flex min-[761px]:flex-col', phoneCell, 'max-[760px]:border-x max-[760px]:border-b-0 max-[760px]:bg-card max-[760px]:px-4 max-[760px]:pt-0 max-[760px]:pb-4')} data-part="box" role="cell" style={{ '--i': index, '--order': order, gridColumn: index + 1, gridRow: row } as CSSProperties}>{children}</div>;
}
