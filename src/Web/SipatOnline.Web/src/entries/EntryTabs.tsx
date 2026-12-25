import { Search } from 'lucide-react';
import { useMemo, type ReactNode, type Ref } from 'react';
import type { EntryPage, EntryRow } from '@/api';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { EmptyState } from '@/components/ui/page';
import { TabCount, Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { whole } from '@/lib/format';
import { cn } from '@/lib/utils';
import LoadingState from '@/components/LoadingState';
import { EntryList } from './EntryList';
import { byPlace } from './entryStatus';
import { tabs, type Tab } from './entryGroups';

/** A list that fits the eyes needs no search. */
const fewest = 6;

type Props = {
  /** The last answer, of whichever tab: the counts and whether there is anything to search come from it. */
  book: EntryPage & { search: string };
  /** The answer of this tab, while there is one. */
  current: (EntryPage & { search: string }) | null;
  down: string;
  tab: Tab;
  onTab: (tab: string) => void;
  query: string;
  onQuery: (query: string) => void;
  ref: Ref<HTMLDivElement>;
  card: (row: EntryRow) => ReactNode;
  pagination: ReactNode;
};

/** The three tabs, the search and the companies of the tab that is open. */
export function EntryTabs({ book, current, down, tab, onTab, query, onQuery, ref, card, pagination }: Props) {
  const places = useMemo(() => byPlace(current?.items ?? []), [current]);
  const cards = (label: string, shown: EntryRow[]) => <EntryList label={label} rows={shown}>{card}</EntryList>;
  const counts: Record<Tab, number> = { pendentes: book.counts.deciding + book.counts.owing, 'em-dia': book.counts.settled, encerradas: book.counts.closed };
  const total = counts.pendentes + counts['em-dia'] + counts.encerradas;
  const nothing = (title: string, description: string) => (current?.search
    ? <EmptyState action={<Button onClick={() => onQuery('')} variant="outline">Limpar a busca</Button>} description="Os números nas abas mostram onde há resultado." title="Nenhuma empresa aqui com essa busca" />
    : <EmptyState description={description} title={title} />);
  const inTab = (content: ReactNode) => (current ? content : !down && <LoadingState>Carregando as empresas pendentes...</LoadingState>);

  return <Tabs ref={ref} onValueChange={onTab} value={tab}>
    <div className="flex min-w-0 flex-wrap items-end gap-x-6 gap-y-3">
      <TabsList aria-label="Empresas" className="min-w-64 flex-1">
        {(Object.keys(tabs) as Tab[]).map(key => <TabsTrigger key={key} value={key}>{tabs[key]} <TabCount>{whole(counts[key])}</TabCount></TabsTrigger>)}
      </TabsList>
      {(total >= fewest || book.search || query) && <label className="relative flex w-full items-center text-muted-foreground sm:w-72">
        <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
        <Input aria-label="Buscar empresa, comprador, pedido ou CNPJ" className="pl-9" onChange={event => onQuery(event.target.value)} placeholder="Empresa, comprador ou CNPJ" type="search" value={query} />
      </label>}
    </div>
    <TabsContent className="gap-8" value="pendentes">{inTab(<>
      {counts.pendentes === 0 && nothing('Nada pendente', 'Ninguém espera a sua liberação, e quem já entrou pagou.')}
      {places.deciding.length > 0 && <Group count={book.counts.deciding} title="Esperando a sua decisão" urgent>{cards('Esperando a sua decisão', places.deciding)}</Group>}
      {places.owing.length > 0 && <Group count={book.counts.owing} title="Já liberadas, falta o pagamento">{cards('Já liberadas, falta o pagamento', places.owing)}</Group>}
    </>)}</TabsContent>
    <TabsContent value="em-dia">{inTab(counts['em-dia'] > 0 ? cards('Em dia', places.settled) : nothing('Nenhuma em dia ainda', 'Quem tem a entrada liberada e o pagamento feito fica aqui.'))}</TabsContent>
    <TabsContent value="encerradas">{inTab(counts.encerradas > 0 ? cards('Encerradas', places.closed) : nothing('Nenhuma encerrada', 'As bloqueadas e as que tiveram o dinheiro devolvido ficam aqui.'))}</TabsContent>
    {pagination}
  </Tabs>;
}

/** One of the two halves of what is pending: the ones for the operation to decide, and the ones that only owe. */
function Group({ title, count, urgent = false, children }: { title: string; count: number; urgent?: boolean; children: ReactNode }) {
  return <section aria-label={title} className="grid min-w-0 gap-4">
    <h2 className="m-0 flex items-center gap-2 text-[0.9375rem] leading-snug font-semibold">
      {title} <span className={cn('min-w-6 rounded-full px-1.5 py-px text-center text-xs tabular-nums', urgent ? 'bg-signal font-bold text-on-signal' : 'bg-muted font-medium text-muted-foreground')}>{whole(count)}</span>
    </h2>
    {children}
  </section>;
}
