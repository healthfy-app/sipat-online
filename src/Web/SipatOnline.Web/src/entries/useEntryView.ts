import { useSearchParams } from 'react-router-dom';
import { alone, isTab, type Alone, type Tab } from './entryGroups';

/** What the address says of the page: the tab and, of the pending ones, the number of the top that is listed alone (`figure`, for the server). */
export function useEntryView() {
  const [params, setParams] = useSearchParams();
  const [asked, number] = [params.get('aba'), params.get('so')];
  const tab: Tab = isTab(asked) ? asked : 'pendentes';
  const only = tab === 'pendentes' && number !== null && number in alone ? number as Alone : null;
  const show = (next: Tab, which: Alone | null = null) =>
    setParams({ ...(next !== 'pendentes' && { aba: next }), ...(which && { so: which }) }, { replace: true });
  return { tab, only, figure: only ? alone[only].figure : undefined, show };
}
