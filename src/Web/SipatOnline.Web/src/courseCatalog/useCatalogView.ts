import { useEffect, useEffectEvent } from 'react';
import { useSearchParams } from 'react-router-dom';
import { gameTypeOptions } from '@/games/gamificationGames';
import type { CatalogTab } from './CatalogToolbar';
import type { CatalogFilters, StatusFilter } from './catalogFilters';

/** The videos have their own page (/platform/videos); this one keeps the content that uses them. */
const catalogTabs: CatalogTab[] = ['courses', 'modules', 'plans'];
/** The last view of the library (tab, search and filters), kept for the session so coming back from an editor finds it as it was. */
const viewKey = 'sipat-library-view';
/** The library's view (tab, search and filters), kept in the address and brought back on coming back. */
export function useCatalogView() {
  const [params, setParams] = useSearchParams();
  const requestedTab = params.get('aba');
  const tab: CatalogTab = catalogTabs.includes(requestedTab as CatalogTab) ? (requestedTab as CatalogTab) : 'courses';
  const filters: CatalogFilters = {
    query: params.get('q') ?? '',
    // the list opens without the ended and the finished; the filter brings them back
    status: (params.get('status') as StatusFilter | null) ?? 'active',
    category: params.get('categoria') ?? 'all',
    owner: params.get('empresa') ?? 'all',
  };
  // the games tab: '' every game, 'none' those without an assunto, or one assunto
  const subjectFilter = params.get('assunto') ?? '';
  // the games tab opens on the kinds of game; one kind chosen shows its games
  const gameType = gameTypeOptions.find((option) => option.value === params.get('tipo'));

  function patchParams(updates: Record<string, string | null>) {
    setParams((current) => {
      const next = new URLSearchParams(current);
      for (const [key, value] of Object.entries(updates)) {
        // "all" is where every filter starts, except the phase, which starts on the active ones
        if (value === null || value === '' || value === (key === 'status' ? 'active' : 'all')) next.delete(key); else next.set(key, value);
      }
      return next;
    }, { replace: true });
  }
  // each tab has its own list: what was typed or filtered in one never follows to another
  const setTab = (next: CatalogTab) => patchParams({
    aba: next === 'courses' ? null : next, q: null, status: null, categoria: null, empresa: null, assunto: null, tipo: null,
  });
  const changeFilters = (patch: Partial<CatalogFilters>) => patchParams({
    ...('query' in patch ? { q: patch.query ?? '' } : {}),
    ...('status' in patch ? { status: patch.status ?? 'active' } : {}),
    ...('category' in patch ? { categoria: patch.category ?? 'all' } : {}),
    ...('owner' in patch ? { empresa: patch.owner ?? 'all' } : {}),
  });
  const clearFilters = () => patchParams({ q: null, status: null, categoria: null, empresa: null, assunto: null });
  /** From an empty list: every training, the ended and the finished too. */
  const showEverything = () => patchParams({ q: null, status: 'all', categoria: null, empresa: null, assunto: null });

  // coming back to the library (from an editor, another screen) restores the view it had
  const restore = useEffectEvent(() => {
    try {
      const saved = sessionStorage.getItem(viewKey);
      if (saved && params.toString() === '') setParams(new URLSearchParams(saved), { replace: true });
    } catch { /* no storage: the library simply opens clean */ }
  });
  useEffect(() => { restore(); }, []);
  useEffect(() => {
    // the tab and the filters come back; a search typed long ago would only hide the list
    const kept = new URLSearchParams(params);
    kept.delete('q');
    try { sessionStorage.setItem(viewKey, kept.toString()); } catch { /* idem */ }
  }, [params]);

  return { requestedTab, tab, filters, subjectFilter, gameType, patchParams, setTab, changeFilters, clearFilters, showEverything };
}
