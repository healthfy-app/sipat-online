import { Search } from 'lucide-react';
import { useMemo, type ReactNode, type Ref } from 'react';
import type { EntryPage, EntryRow } from '@/api';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { EmptyState } from '@/components/ui/page';
import { TabCount, Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { whole } from '@/lib/format';
import LoadingState from '@/components/LoadingState';
import { EntryList } from './EntryList';
import { byPlace } from './entryStatus';
import { isTab, tabs, type Alone, type Tab } from './entryGroups';
import { PendingEntries } from './PendingEntries';

/** A list that fits the eyes needs no search. */
const fewest = 6;

type Props = {
  /** The last answer, of whichever tab: the counts and whether there is anything to search come from it. */
  book: EntryPage & { search: string };
  /** The answer of this tab, while there is one. */
  current: (EntryPage & { search: string }) | null;
  down: string;
  tab: Tab;
  /** Of the pending ones, the number of the top that is listed alone. */
  only: Alone | null;
  onTab: (tab: Tab) => void;
  query: string;
  onQuery: (query: string) => void;
  ref: Ref<HTMLDivElement>;
  card: (row: EntryRow) => ReactNode;
  pagination: ReactNode;
};

/** The three tabs, the search and the companies of the tab that is open. */
export function EntryTabs({ book, current, down, tab, only, onTab, query, onQuery, ref, card, pagination }: Props) {
  const places = useMemo(() => byPlace(current?.items ?? []), [current]);
  const cards = (label: string, shown: EntryRow[]) => <EntryList label={label} rows={shown}>{card}</EntryList>;
  const counts: Record<Tab, number> = { pendentes: book.counts.deciding + book.counts.owing, 'em-dia': book.counts.settled, encerradas: book.counts.closed };
  const total = counts.pendentes + counts['em-dia'] + counts.encerradas;
  const nothing = (title: string, description: string) => (current?.search
    ? <EmptyState action={<Button onClick={() => onQuery('')} variant="outline">Limpar a busca</Button>} description="Os números nas abas mostram onde há resultado." title="Nenhuma empresa aqui com essa busca" />
    : <EmptyState description={description} title={title} />);
  const inTab = (content: ReactNode) => (current ? content : !down && <LoadingState>Carregando as empresas pendentes...</LoadingState>);

  return <Tabs ref={ref} onValueChange={next => { if (isTab(next)) onTab(next); }} value={tab}>
    <div className="flex min-w-0 flex-wrap items-end gap-x-6 gap-y-3">
      <TabsList aria-label="Empresas" className="min-w-64 flex-1">
        {(Object.keys(tabs) as Tab[]).map(key => <TabsTrigger key={key} value={key}>{tabs[key]} <TabCount>{whole(counts[key])}</TabCount></TabsTrigger>)}
      </TabsList>
      {(total >= fewest || book.search || query) && <label className="relative flex w-full items-center text-muted-foreground sm:w-72">
        <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
        <Input aria-label="Buscar empresa, comprador, pedido ou CNPJ" className="pl-9" onChange={event => onQuery(event.target.value)} placeholder="Empresa, comprador ou CNPJ" type="search" value={query} />
      </label>}
    </div>
    <TabsContent className="gap-8" value="pendentes">{inTab(current && <PendingEntries cards={cards} nothing={nothing} onAll={() => onTab('pendentes')} only={only} page={current} />)}</TabsContent>
    <TabsContent value="em-dia">{inTab(counts['em-dia'] > 0 ? cards('Em dia', places.settled) : nothing('Nenhuma em dia ainda', 'Quem tem a entrada liberada e o pagamento feito fica aqui.'))}</TabsContent>
    <TabsContent value="encerradas">{inTab(counts.encerradas > 0 ? cards('Encerradas', places.closed) : nothing('Nenhuma encerrada', 'As bloqueadas e as que tiveram o dinheiro devolvido ficam aqui.'))}</TabsContent>
    {pagination}
  </Tabs>;
}
