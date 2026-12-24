import { CheckCheck, Search } from 'lucide-react';
import type { SignupQueue } from '@/api';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import SelectCheck from '@/components/ui/select-check';
import { whole } from '@/lib/format';
import { cn } from '@/lib/utils';

/** Selecting the listed ones, the search, and letting in at once everybody who has nothing against them. */
export function QueueToolbar({ queue, query, search, chosen, busy, onSelectAll, onSearch, onApproveClean }: {
  queue: SignupQueue | null; query: string; search: string; chosen: number; busy: boolean;
  onSelectAll: (on: boolean) => void; onSearch: (query: string) => void; onApproveClean: () => void;
}) {
  const listed = queue?.items.length ?? 0;
  return <div className={cn('flex flex-wrap items-center gap-3', queue?.total === 0 && !query && !search && 'hidden')}>
    {listed > 0 && <span className="inline-flex items-center gap-2 text-sm font-medium text-muted-foreground">
      <SelectCheck checked={chosen === listed} label="Selecionar todos os listados" mixed={chosen > 0} onChange={onSelectAll} />Selecionar
    </span>}
    <label className="relative flex min-w-48 flex-1 items-center text-muted-foreground">
      <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
      <Input aria-label="Buscar por nome ou matrícula" className="pl-9" onChange={event => onSearch(event.target.value)} placeholder="Buscar por nome ou matrícula" type="search" value={query} />
    </label>
    {queue && queue.clean > 1 && !search && chosen === 0 && <Button data-write className="w-full" disabled={busy} onClick={onApproveClean}>
      <CheckCheck aria-hidden="true" />Liberar {queue.clean === queue.total ? `todas as ${whole(queue.clean)}` : `as ${whole(queue.clean)} sem alerta`}
    </Button>}
  </div>;
}
