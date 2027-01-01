import { useSearchParams } from 'react-router-dom';

export const tabs = { resumo: 'Resumo', vendas: 'Vendas', orcamentos: 'Orçamentos', recebimento: 'Recebimento' } as const;
export type Tab = keyof typeof tabs;
const isTab = (value: string | null): value is Tab => value !== null && value in tabs;

/** What the address says of the page: the tab and, when it is not the one we are in, the year. Both can be linked to, and Back finds them as they were. */
export function useFinanceView() {
  const [params, setParams] = useSearchParams();
  const [asked, chosen] = [params.get('aba'), params.get('ano')];
  const tab: Tab = isTab(asked) ? asked : 'resumo';
  const year = chosen && /^\d{4}$/.test(chosen) ? Number(chosen) : undefined;
  const go = (next: Tab, of = year) =>
    setParams({ ...(next !== 'resumo' && { aba: next }), ...(of !== undefined && { ano: String(of) }) }, { replace: true });
  return { asked, tab, year, openTab: (next: Tab) => go(next), openYear: (of: number) => go(tab, of) };
}
