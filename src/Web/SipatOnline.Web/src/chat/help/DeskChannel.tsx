import { Check, Headset, MapPin, Search, Smartphone } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { listHelpDesk, type HelpDesk, type HelpRow, type HelpStatus, type HelpThread } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { HelpConversation } from './HelpConversation';
import { Empty, Failure, QueueRow, StatusPill, StripButton } from './HelpPieces';
import { askedStatus, followed, refreshed } from './helpText';
import { deskTalk } from './kinds';
import { subjectOf } from './subjects';
import { sayError } from '@/lib/errorMessage';

const views: { id: HelpStatus; label: string; empty: string }[] = [
  { id: 'waiting', label: 'Esperando', empty: 'Ninguém esperando. Quando um colaborador pedir ajuda, aparece aqui.' },
  { id: 'answered', label: 'Respondidos', empty: 'Nenhum pedido respondido em aberto.' },
  { id: 'closed', label: 'Encerrados', empty: 'Nenhum pedido encerrado.' },
];

/** What the people of the company asked, for the administration to answer: who waits the longest comes first. */
export function DeskHome({ version, onOpen }: { version: string; onOpen: (id: number) => void }) {
  const [view, setView] = useState<HelpStatus>('waiting');
  const [query, setQuery] = useState('');
  const [search, setSearch] = useState('');
  const [desk, setDesk] = useState<HelpDesk | null>(null);
  const [items, setItems] = useState<HelpRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const asked = useRef(0);

  // typing searches a moment after it stops, on the server
  useEffect(() => {
    const timer = window.setTimeout(() => setSearch(query.trim()), 300);
    return () => window.clearTimeout(timer);
  }, [query]);
  const load = useCallback((offset = 0, quiet = false) => {
    const turn = ++asked.current;
    if (!quiet) setLoading(true);
    listHelpDesk({ view, q: search, offset }).then(loaded => {
      if (turn !== asked.current) return;
      setDesk(loaded);
      setItems(current => (offset > 0 ? followed(current, loaded.items) : quiet ? refreshed(current, loaded.items) : loaded.items));
      setError('');
      setLoading(false);
    }, (failure: unknown) => { if (turn === asked.current) { setError(sayError(failure)); setLoading(false); } });
  }, [view, search]);
  const seen = useRef(version);
  useEffect(() => { load(); }, [load]);
  // something arrived or was dealt with: the list follows without starting again
  useEffect(() => { if (seen.current !== version) { seen.current = version; load(0, true); } }, [load, version]);

  return (
    <div className="flex flex-1 flex-col overflow-hidden">
      <div aria-label="Situação dos pedidos" className="grid grid-cols-3 gap-1 border-b border-border p-1.5" role="tablist">
        {views.map(({ id, label }) => {
          const count = desk?.counts[id] ?? 0;
          return (
            <button aria-selected={view === id} className={cn('m-0 min-h-9 cursor-pointer rounded-lg border-0 bg-transparent px-1 text-[0.8125rem] font-semibold text-muted-foreground transition-colors hover:bg-accent focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring',
              view === id && 'bg-accent text-accent-foreground')} key={id} onClick={() => { if (id !== view) { setView(id); setItems([]); } }} role="tab" type="button">
              {label}{id === 'waiting' && count > 0 && <span className="ml-1.5 inline-grid min-w-5 place-items-center rounded-full bg-signal px-1.5 py-0.5 text-[0.6875rem] leading-none font-bold text-on-signal tabular-nums">{count > 99 ? '99+' : count}</span>}
            </button>
          );
        })}
      </div>
      <label className="relative m-0 flex items-center border-b border-border text-muted-foreground">
        <Search aria-hidden="true" className="pointer-events-none absolute left-4 size-4" />
        <input aria-label="Buscar nos pedidos" className="m-0 h-11 w-full border-0 bg-transparent pr-4 pl-10 font-sans text-sm text-foreground outline-none placeholder:text-muted-foreground focus-visible:bg-accent/40"
          onChange={event => setQuery(event.target.value)} placeholder="Buscar por nome ou palavra" type="search" value={query} />
      </label>
      <div className="flex flex-1 flex-col overflow-y-auto [scrollbar-width:thin]">
        {error && items.length === 0 ? <Failure onRetry={() => load()}>{error}</Failure>
          : items.length === 0 ? <Empty>{loading ? 'Carregando…' : search ? 'Nada encontrado com essa busca.' : views.find(item => item.id === view)?.empty}</Empty>
            : <>
                <ul className={cn('m-0 list-none p-0 transition-opacity', loading && 'opacity-60')}>{items.map(row => <li key={row.id}><QueueRow onOpen={() => onOpen(row.id)} row={row} /></li>)}</ul>
                {desk?.more && <Button className="m-3 self-center" disabled={loading} onClick={() => load(items.length)} size="sm" variant="outline">Ver mais</Button>}
              </>}
      </div>
    </div>
  );
}

/** Where the person was and what they were using, when the request says. */
export function Context({ thread }: { thread: HelpThread }) {
  if (!thread.page && !thread.device) return null;
  return (
    <p className="m-0 grid gap-1 text-xs leading-snug text-muted-foreground">
      {thread.page && <span className="flex items-start gap-1.5"><MapPin aria-hidden="true" className="mt-px size-3.5 shrink-0" /><span className="wrap-anywhere">{thread.page}</span></span>}
      {thread.device && <span className="flex items-start gap-1.5"><Smartphone aria-hidden="true" className="mt-px size-3.5 shrink-0" /><span className="wrap-anywhere">{thread.device}</span></span>}
    </p>
  );
}

/**
 * A person's request, for who answers it. What the administration does not know, it asks the operation about, from here;
 * who has no support to ask (a coordinator, the operation itself) has no `onAsk`.
 */
export function DeskConversation({ id, draft, drafts, onThread, onChanged, onAsk, onSupport }: {
  id: number;
  draft?: string;
  drafts: Map<string, string>;
  onThread: (thread: HelpThread) => void;
  onChanged: () => void;
  onAsk?: (thread: HelpThread) => void;
  onSupport: (id: number) => void;
}) {
  return (
    <HelpConversation draft={draft} drafts={drafts} id={id} key={id} onChanged={onChanged} onThread={onThread} talk={deskTalk}>
      {(thread, act, busy) => (
        <div className="grid gap-2 border-b border-border px-4 py-2.5">
          <div className="flex min-h-8 flex-wrap items-center justify-between gap-2">
            <span className="flex flex-wrap items-center gap-1.5">
              <StatusPill asking={false} status={thread.status} />
              <span className="rounded-full bg-muted px-2 py-0.5 text-xs font-semibold text-muted-foreground">{subjectOf(thread.subject).name}</span>
            </span>
            {thread.status !== 'closed' && <StripButton disabled={busy} icon={Check} onClick={() => void act(deskTalk.close)}>Encerrar</StripButton>}
          </div>
          <Context thread={thread} />
          {(thread.support || onAsk) && <div className="flex flex-wrap gap-1.5">{thread.support
            ? <StripButton icon={Headset} onClick={() => onSupport(thread.support!.id)}>Suporte SIPAT Online: {askedStatus[thread.support.status].toLocaleLowerCase('pt-BR')}</StripButton>
            : <StripButton icon={Headset} onClick={() => onAsk?.(thread)}>Pedir suporte à SIPAT Online</StripButton>}</div>}
        </div>
      )}
    </HelpConversation>
  );
}
