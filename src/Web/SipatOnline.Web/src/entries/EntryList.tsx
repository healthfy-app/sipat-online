import { useState, type ReactNode } from 'react';
import type { EntryRow } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';

const step = 60;

/** The companies as cards, the first ones at once and the rest when asked: a long history is not drawn whole. */
export function EntryList({ label, rows, children }: { label: string; rows: EntryRow[]; children: (row: EntryRow) => ReactNode }) {
  const [most, setMost] = useState(step);
  const left = rows.length - most;
  return <div className="grid gap-4">
    <ul aria-label={label} className={cn('m-0 grid list-none grid-cols-[repeat(auto-fill,minmax(min(100%,20rem),1fr))] gap-3 p-0', cascade)}>{rows.slice(0, most).map(children)}</ul>
    {left > 0 && <Button className="justify-self-center" onClick={() => setMost(most + step)} variant="outline">Mostrar mais {Math.min(step, left)}</Button>}
  </div>;
}
