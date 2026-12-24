import type { ReactNode } from 'react';
import type { HelpRow } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { Empty, Failure } from './HelpPieces';
import type { useHelpList } from './useHelpList';

/** The requests of a list, or why there is none on the screen. `children` is how each one shows. */
export function HelpList({ list, empty, children }: { list: ReturnType<typeof useHelpList>; empty: string; children: (row: HelpRow) => ReactNode }) {
  const { desk, items, loading, error, load } = list;
  if (items.length === 0) return error ? <Failure onRetry={() => load()}>{error}</Failure> : <Empty>{loading ? 'Carregando…' : empty}</Empty>;
  return <>
    <ul className={cn('m-0 list-none p-0 transition-opacity', loading && 'opacity-60')}>{items.map(row => <li key={row.id}>{children(row)}</li>)}</ul>
    {desk?.more && <Button className="m-3 self-center" disabled={loading} onClick={() => load(items.length)} size="sm" variant="outline">Ver mais</Button>}
  </>;
}
