import { Search, X } from 'lucide-react';
import { useState } from 'react';
import type { CalendarCompany } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { Input } from '@/components/ui/input';

/**
 * The search of a company, in the bar of the calendar. With a company alone on the calendar the field holds it: its name
 * in the place of the search, where it is seen from anywhere on the page, and beside it the way back to every company. A
 * click on the name searches for another one. Enter chooses the first company found.
 */
export function CompanySearch({ search, alone, chosen, onSearch, onEnter, onLeave }: {
  search: string;
  /** A company is alone on the calendar; `chosen` is it, once its name came. */
  alone: boolean; chosen: CalendarCompany | null;
  onSearch: (search: string) => void;
  /** Enter was pressed with something written. */
  onEnter: () => void;
  onLeave: () => void;
}) {
  const [seeking, setSeeking] = useState(false);
  if (alone && !seeking && !search) {
    return (
      <div className="flex h-9 min-w-0 items-center gap-1 rounded-full border border-primary/30 bg-primary/8 pr-1 pl-1.5 max-sm:flex-1 sm:w-60 motion-safe:animate-surface-arrive">
        <button
          aria-label={chosen ? `${chosen.name}: buscar outra empresa` : 'Buscar outra empresa'}
          className="m-0 flex h-full min-h-0 min-w-0 flex-1 cursor-pointer items-center gap-2 rounded-full border-0 bg-transparent p-0 text-left focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
          onClick={() => setSeeking(true)}
          title="Buscar outra empresa"
          type="button"
        >
          {chosen && <CompanyAvatar className="size-6 rounded-full text-[0.625rem]" logo={chosen.logoReference} name={chosen.name} />}
          <span className="truncate text-[0.8125rem] font-semibold text-forest" data-no-translate>{chosen?.name}</span>
        </button>
        <button
          aria-label="Mostrar todas as empresas"
          className="relative m-0 grid size-7 min-h-0 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-forest transition-colors duration-150 after:absolute after:-inset-2 hover:bg-primary/12 focus-visible:outline-2 focus-visible:outline-ring"
          onClick={onLeave}
          title="Mostrar todas as empresas"
          type="button"
        >
          <X aria-hidden="true" className="size-3.5" />
        </button>
      </div>
    );
  }
  return (
    <label className="relative flex min-w-0 items-center text-muted-foreground max-sm:flex-1">
      <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
      <Input
        aria-label="Buscar empresa"
        autoFocus={seeking}
        className="h-9 rounded-full pl-9 sm:w-60"
        onBlur={() => setSeeking(false)}
        onChange={event => onSearch(event.target.value)}
        onKeyDown={event => {
          // the search is over: with a company chosen, its name takes the place of the field again
          if (event.key === 'Enter' && search.trim()) { setSeeking(false); onEnter(); }
          if (event.key === 'Escape' && !search) event.currentTarget.blur();
        }}
        placeholder="Buscar empresa"
        type="search"
        value={search}
      />
    </label>
  );
}
