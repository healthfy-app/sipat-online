import { useEffect, useState } from 'react';
import { getPlatformCompanyEmployees, type Place, type PlatformCompanyEmployeePage } from '@/api';
import { usePageSize } from '@/components/ui/pagination';
import { usePlaceReset } from '@/trainings/audience/unitScope';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

/** How many people are read at a time to select everyone. */
const mostAtOnce = limits.page;
const searchDelay = 300;

/** The company's collaborators as filtered, a page at a time, and who is selected among them. */
export function useCompanyEmployees(companyId: string, place: Place | undefined, initialSearch: string) {
  const [page, setPage] = useState<PlatformCompanyEmployeePage | null>(null);
  const [size, setSize] = usePageSize();
  const [searchInput, setSearchInput] = useState(initialSearch);
  const [search, setSearch] = useState(initialSearch);
  const [includeInactive, setIncludeInactive] = useState(false);
  const [offset, setOffset] = useState(0);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');
  const [reload, setReload] = useState(0);
  const [selected, setSelected] = useState<Set<string>>(new Set());

  // the list filters as the operator types, like the list of companies
  useEffect(() => {
    const term = searchInput.trim();
    if (term === search) return;
    const timer = window.setTimeout(() => { setOffset(0); setSearch(term); }, searchDelay);
    return () => window.clearTimeout(timer);
  }, [searchInput, search]);

  // another unit chosen in the sidebar is another list, from its first page
  usePlaceReset(() => { setOffset(0); setSelected(new Set()); });

  useEffect(() => {
    let current = true;
    setIsLoading(true);
    setError('');
    getPlatformCompanyEmployees(companyId, { offset, limit: size, search, includeInactive, place })
      .then((result) => { if (current) setPage(result); })
      .catch((loadError) => {
        if (!current) return;
        setPage(null);
        setError(getErrorMessage(loadError, 'Não foi possível carregar os colaboradores.'));
      })
      .finally(() => { if (current) setIsLoading(false); });
    return () => { current = false; };
  }, [companyId, includeInactive, offset, size, search, reload, place]);

  /** Everyone the list has with this search, the other pages too, added to who is already selected. */
  async function everyone() {
    const all = new Set(selected);
    for (let next = 0, total = 1; next < total; next += mostAtOnce) {
      const part = await getPlatformCompanyEmployees(companyId, { offset: next, limit: mostAtOnce, search, includeInactive, place });
      part.items.forEach((employee) => all.add(employee.id));
      total = part.totalCount;
    }
    return all;
  }

  return {
    page, size, setSize, searchInput, setSearchInput, search, includeInactive, setIncludeInactive, offset, setOffset,
    isLoading, error, setError, reload: () => setReload((value) => value + 1), selected, setSelected, everyone,
  };
}
