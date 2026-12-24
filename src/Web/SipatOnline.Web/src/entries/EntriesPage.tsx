import { Search, X } from 'lucide-react';
import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { latestOnly } from '@/lib/latestOnly';
import { Link, useSearchParams } from 'react-router-dom';
import { changeEntry, getPaymentAccount, listEntries, sayEntryPayment, type EntryRow } from '@/api';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { EmptyState, Page, PageHeader, Stat } from '@/components/ui/page';
import { TabCount, Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { money } from '@/finance/format';
import { finder } from '@/lib/search';
import { cn } from '@/lib/utils';
import LoadingState from '@/LoadingState';
import { say } from '@/signup/signupText';
import { EntryCard, statusId } from './EntryCard';
import { EntryChangeDialog } from './EntryChangeDialog';
import { EntryList } from './EntryList';
import { byPlace, entriesChanged, numbersOf, placeOf, type EntryPlace } from './entryStatus';
import { askingOf, doneOf, type EntryChange } from './entryWords';
import { whole, plural } from '@/lib/format';

const tabs = { pendentes: 'Pendentes', 'em-dia': 'Em dia', encerradas: 'Encerradas' } as const;
type Tab = keyof typeof tabs;
const isTab = (value: string | null): value is Tab => value !== null && value in tabs;
const tabOf: Record<EntryPlace, Tab> = { deciding: 'pendentes', owing: 'pendentes', settled: 'em-dia', closed: 'encerradas' };

const refreshEvery = 20_000;
const noticeFor = 10_000;
/** A list that fits the eyes needs no search. */
const fewest = 6;

/**
 * The companies that bought by boleto and did not wait for the payment. Letting one in does not take it out of the pending
 * ones: it stays there until it pays, and the operation moves its entry and its payment apart, whenever it wants. Who
 * buys, pays or is decided elsewhere shows up by itself.
 */
export default function EntriesPage() {
  const [params, setParams] = useSearchParams();
  const asked = params.get('aba');
  const tab = isTab(asked) ? asked : 'pendentes';
  const [book, setBook] = useState<{ chatAddress: string; entries: EntryRow[] } | null>(null);
  /** Why there is no list to show. With one on the screen, a round that fails is followed by another. */
  const [down, setDown] = useState('');
  const [notice, setNotice] = useState('');
  const [refusal, setRefusal] = useState('');
  const [query, setQuery] = useState('');
  const [working, setWorking] = useState<string[]>([]);
  const [doubtful, setDoubtful] = useState<EntryChange | null>(null);

  // a list asked for before a change is older than what the change answered
  const [lists] = useState(latestOnly);
  const load = useCallback(async (quiet = false) => {
    const stillCounts = lists.ask();
    if (!quiet) setDown('');
    try {
      const found = await listEntries();
      if (!stillCounts()) return;
      setBook(found);
      setDown('');
    } catch (failure) { if (stillCounts()) setDown(say(failure)); }
  }, [lists]);
  useEffect(() => { void load(); return lists.forget; }, [load, lists]);
  const isWorking = working.length > 0;
  useEffect(() => {
    const refresh = () => { if (!document.hidden && !isWorking) void load(true); };
    const timer = window.setInterval(refresh, refreshEvery);
    document.addEventListener('visibilitychange', refresh);
    return () => { window.clearInterval(timer); document.removeEventListener('visibilitychange', refresh); };
  }, [load, isWorking]);

  // what was done is told for a while; what went wrong stays to be read
  useEffect(() => {
    if (!notice) return;
    const timer = window.setTimeout(() => setNotice(''), noticeFor);
    return () => window.clearTimeout(timer);
  }, [notice]);

  const rows = book?.entries;
  const numbers = useMemo(() => numbersOf(byPlace(rows ?? [])), [rows]);
  // the counts of the tabs follow the search, so that what is not in this one is seen to be in another
  const places = useMemo(() => {
    const isFound = finder(query);
    return byPlace((rows ?? []).filter(row => isFound([row.company, row.key, row.name, row.email, row.number], [row.cnpj, row.phone])));
  }, [rows, query]);

  // the card changes groups, or tabs, and the button that was pressed goes with it: the keyboard goes on from the status
  // that changed or, when the card left this tab, from the tab
  const list = useRef<HTMLDivElement>(null);
  const changed = useRef('');
  useEffect(() => {
    const status = changed.current;
    changed.current = '';
    if (!status || document.activeElement !== document.body) return;
    (document.getElementById(status) ?? list.current?.querySelector<HTMLElement>('[role="tabpanel"][data-state="active"]'))?.focus({ preventScroll: true });
  }, [book]);

  /** Makes the change, and what came back takes the place of what was there. */
  async function make(change: EntryChange) {
    const { id } = change.row;
    setWorking(now => [...now, id]); setNotice(''); setRefusal('');
    try {
      const line = change.what === 'entry' ? await changeEntry(change.row.id, change.to) : await sayEntryPayment(change.row.id, change.to);
      lists.forget();
      changed.current = statusId(line, change.what);
      setBook(now => now && { ...now, entries: now.entries.map(item => (item.id === line.id ? line : item)) });
      // the question of another company may have been opened meanwhile
      setDoubtful(now => (now === change ? null : now));
      const place = tabOf[placeOf(line)];
      setNotice(`${doneOf(change)}${place === tab ? '' : ` Agora está na aba ${tabs[place]}.`}`);
      window.dispatchEvent(new Event(entriesChanged));
    } catch (failure) {
      // somebody else, or the bank, was faster: the screen goes back to how things are
      void load(true);
      throw failure;
    } finally { setWorking(now => now.filter(item => item !== id)); }
  }
  /** The order became another SIPAT of an existing company: the line the server answered takes the place of the old one. */
  const joined = (line: EntryRow, company: string) => {
    lists.forget();
    setBook(now => now && { ...now, entries: now.entries.map(item => (item.id === line.id ? line : item)) });
    setRefusal('');
    setNotice(`O pedido ${line.number} agora é outra SIPAT da ${company}.`);
    window.dispatchEvent(new Event(entriesChanged));
  };
  const change = (wanted: EntryChange) => {
    if (askingOf(wanted)) setDoubtful(wanted);
    else make(wanted).catch((failure: unknown) => setRefusal(say(failure)));
  };
  const copy = (row: EntryRow) => void navigator.clipboard.writeText(row.boleto?.text ?? '')
    .then(() => { setRefusal(''); setNotice(`Linha do boleto da ${row.company} copiada.`); }, () => setRefusal('Não foi possível copiar. Confira se o navegador deixa copiar.'));

  const cards = (label: string, shown: EntryRow[]) => <EntryList label={label} rows={shown}>
    {row => <EntryCard busy={working.includes(row.id)} chatAddress={book?.chatAddress ?? ''} key={row.id} onChange={change} onCopy={copy} onJoined={joined} row={row} />}
  </EntryList>;
  const counts: Record<Tab, number> = { pendentes: places.deciding.length + places.owing.length, 'em-dia': places.settled.length, encerradas: places.closed.length };
  const nothing = (title: string, description: string) => (query.trim()
    ? <EmptyState action={<Button onClick={() => setQuery('')} variant="outline">Limpar a busca</Button>} description="Os números nas abas mostram onde há resultado." title="Nenhuma empresa aqui com essa busca" />
    : <EmptyState description={description} title={title} />);
  const doubt = doubtful && askingOf(doubtful);

  return <Page>
    <PageHeader description="Quem comprou por boleto e não esperou o banco. A entrada e o pagamento são separados: mude cada um quando quiser." eyebrow="OPERAÇÃO" title="Empresas pendentes" />
    {/* there before there is anything to tell, so that it is read aloud when there is */}
    <div className={notice || refusal ? 'sticky top-3 z-20 grid gap-2 max-[860px]:top-[4.5rem]' : 'sr-only'}>
      <p className={cn('m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success shadow-card', !notice && 'sr-only')} role="status">{notice}</p>
      {refusal && <div className="flex items-start gap-2 rounded-md bg-destructive-soft py-1 pr-1 pl-3 shadow-card" role="alert">
        <p className="m-0 min-w-0 flex-1 py-1.5 text-sm font-medium text-destructive">{refusal}</p>
        <Button aria-label="Fechar o aviso" className="text-destructive hover:bg-destructive/10 hover:text-destructive" onClick={() => setRefusal('')} size="icon-sm" variant="ghost"><X aria-hidden="true" /></Button>
      </div>}
    </div>
    {!book && down && <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
      <p className="m-0 text-sm font-medium text-destructive">{down}</p>
      <Button onClick={() => void load()} size="sm" variant="outline">Tentar novamente</Button>
    </div>}
    {!book && !down && <LoadingState className="list-state">Carregando as empresas pendentes...</LoadingState>}
    {book && book.entries.length === 0 && <NoEntries />}

    {/* the four side by side, or two and two: never three and one left alone under them */}
    {book && book.entries.length > 0 && <section aria-label="Resumo das pendentes" className="@container"><div className="grid grid-cols-2 gap-3 @min-[46rem]:grid-cols-4 max-[480px]:*:px-4 max-[480px]:[&_strong]:text-xl">
      <Stat className="content-start" hint={numbers.unready > 0 ? `e mais ${whole(numbers.unready)} sem a senha criada` : numbers.ready > 0 ? 'com a senha já criada' : 'ninguém na fila'} label="Esperando você" value={whole(numbers.ready)} />
      <Stat className="content-start" hint={plural(numbers.due.count, 'empresa no prazo', 'empresas no prazo')} label="A receber" value={money(numbers.due.value)} />
      <Stat className={cn('content-start', numbers.late.count > 0 && '[&_strong]:text-destructive')} hint={plural(numbers.late.count, 'empresa fora do prazo', 'empresas fora do prazo')} label="Em atraso" value={money(numbers.late.value)} />
      <Stat className="content-start" hint="com a entrada liberada e pagas" label="Em dia" value={whole(numbers.settled)} />
    </div></section>}

    {book && book.entries.length > 0 && <Tabs ref={list} onValueChange={next => setParams(next === 'pendentes' ? {} : { aba: next }, { replace: true })} value={tab}>
      <div className="flex min-w-0 flex-wrap items-end gap-x-6 gap-y-3">
        <TabsList aria-label="Empresas" className="min-w-64 flex-1">
          {(Object.keys(tabs) as Tab[]).map(key => <TabsTrigger key={key} value={key}>{tabs[key]} <TabCount>{whole(counts[key])}</TabCount></TabsTrigger>)}
        </TabsList>
        {book.entries.length >= fewest && <label className="relative flex w-full items-center text-muted-foreground sm:w-72">
          <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
          <Input aria-label="Buscar empresa, comprador, pedido ou CNPJ" className="pl-9" onChange={event => setQuery(event.target.value)} placeholder="Empresa, comprador ou CNPJ" type="search" value={query} />
        </label>}
      </div>
      <TabsContent className="gap-8" value="pendentes">
        {counts.pendentes === 0 && nothing('Nada pendente', 'Ninguém espera a sua liberação, e quem já entrou pagou.')}
        {places.deciding.length > 0 && <Group count={places.deciding.length} title="Esperando a sua decisão" urgent>{cards('Esperando a sua decisão', places.deciding)}</Group>}
        {places.owing.length > 0 && <Group count={places.owing.length} title="Já liberadas, falta o pagamento">{cards('Já liberadas, falta o pagamento', places.owing)}</Group>}
      </TabsContent>
      <TabsContent value="em-dia">{counts['em-dia'] > 0 ? cards('Em dia', places.settled) : nothing('Nenhuma em dia ainda', 'Quem tem a entrada liberada e o pagamento feito fica aqui.')}</TabsContent>
      <TabsContent value="encerradas">{counts.encerradas > 0 ? cards('Encerradas', places.closed) : nothing('Nenhuma encerrada', 'As bloqueadas e as que tiveram o dinheiro devolvido ficam aqui.')}</TabsContent>
    </Tabs>}

    {doubtful && doubt && <EntryChangeDialog asking={doubt} onClose={() => setDoubtful(null)} onConfirm={() => make(doubtful)} />}
  </Page>;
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

/** Nobody bought by boleto yet: either it is a matter of time, or the boletos are turned off. */
function NoEntries() {
  const [isOff, setIsOff] = useState<boolean>();
  useEffect(() => {
    let current = true;
    const tell = (off: boolean) => { if (current) setIsOff(off); };
    getPaymentAccount().then(account => tell(!account.ways?.boleto), () => tell(false));
    return () => { current = false; };
  }, []);
  // one answer, and not one that turns into the other
  if (isOff === undefined) return null;
  return isOff
    ? <EmptyState action={<Button asChild><Link to="/platform/financeiro?aba=recebimento">Ligar em Recebimento</Link></Button>} description="Com ele ligado, quem comprar por boleto no site cria a senha na hora e aparece aqui para você liberar." title="O boleto ainda está desligado" />
    : <EmptyState description="Quem comprar por boleto no site aparece aqui assim que o boleto for gerado, antes mesmo de pagar." title="Nenhuma empresa pendente" />;
}
