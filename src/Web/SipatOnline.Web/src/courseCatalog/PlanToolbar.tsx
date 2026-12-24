import { Search } from 'lucide-react';
import { Input } from '@/components/ui/input';

/** What the panel is for, folding every category at once and the search. */
export default function PlanToolbar({ query, onQuery, foldable, allCollapsed, onFoldAll }: {
  query: string; onQuery: (query: string) => void;
  /** There is more than one category to fold and no search opening them. */
  foldable: boolean; allCollapsed: boolean; onFoldAll: () => void;
}) {
  return (
    <div className="flex flex-col gap-3 md:flex-row md:items-end md:justify-between">
      <p className="m-0 max-w-xl text-sm text-muted-foreground">
        Escolha os treinamentos que cada plano pode usar. Todos começam liberados; ao tirar um treinamento de um plano, as empresas daquele plano deixam de vê-lo.
      </p>
      <div className="flex items-center gap-2">
        {foldable && <button className="h-9 shrink-0 cursor-pointer rounded-md px-2.5 text-sm font-medium text-muted-foreground hover:bg-muted hover:text-foreground"
          onClick={onFoldAll} type="button">
          {allCollapsed ? 'Expandir todos' : 'Recolher todos'}
        </button>}
        <label className="relative block w-full md:w-72">
          <span className="sr-only">Buscar treinamento</span>
          <Search aria-hidden="true" className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input className="pl-9" onChange={event => onQuery(event.target.value)} placeholder="Buscar treinamento" type="search" value={query} />
        </label>
      </div>
    </div>
  );
}
