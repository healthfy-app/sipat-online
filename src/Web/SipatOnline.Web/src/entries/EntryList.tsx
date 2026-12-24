import type { ReactNode } from 'react';
import type { EntryRow } from '@/api';
import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';

/** The companies of a page, as cards. */
export function EntryList({ label, rows, children }: { label: string; rows: EntryRow[]; children: (row: EntryRow) => ReactNode }) {
  return <ul aria-label={label} className={cn('m-0 grid list-none grid-cols-[repeat(auto-fill,minmax(min(100%,20rem),1fr))] gap-3 p-0', cascade)}>{rows.map(children)}</ul>;
}
