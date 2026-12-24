import { ArrowLeft, BookPlus, Check, Headset, Search } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { listSupportDesk, type HelpArticleDraft, type HelpRow, type HelpStatus, type HelpThread, type SupportDesk, type SupportQuery } from '@/api';
import { Button } from '@/components/ui/button';
import { NativeSelect } from '@/components/ui/input';
import { cn } from '@/lib/utils';
import { Context } from './DeskChannel';
import { draftOf, FaqDialog } from './FaqDialog';
import { HelpConversation } from './HelpConversation';
import { followed, refreshed } from './helpText';
import { Empty, Failure, QueueRow, StatusPill, StripButton } from './HelpPieces';
import { operationTalk } from './kinds';
import { subjectOf } from './subjects';
import { supportChanged } from './SupportBadge';
import { sayError } from '@/lib/errorMessage';

type View = SupportQuery['view'];
const EVERY = 20_000;
const views: { id: View; label: string; empty: string }[] = [
  { id: 'waiting', label: 'Para responder', empty: 'Nenhuma empresa esperando. Quando um administrador pedir suporte, aparece aqui.' },
  { id: 'answered', label: 'Respondidos', empty: 'Nenhum pedido respondido em aberto.' },
  { id: 'closed', label: 'Encerrados', empty: 'Nenhum pedido encerrado.' },
  { id: 'participants', label: 'Dos participantes', empty: 'Os participantes ainda não pediram ajuda.' },
];
const situations: { id: HelpStatus | ''; label: string }[] = [
  { id: '', label: 'Todas as situações' }, { id: 'waiting', label: 'Esperando a empresa' }, { id: 'answered', label: 'Respondidos' }, { id: 'closed', label: 'Encerrados' },
];

/**
 * The support of every company, on a wide screen: who waits for the operation, the longest first, and the conversation.
 * What the people of the companies ask their own administration is here to be read: it is where the frequent questions come from.
 */
export function SupportReader() {
  const [view, setView] = useState<View>('waiting');
  const [status, setStatus] = useState<HelpStatus | ''>('');
  const [companyId, setCompanyId] = useState('');
  const [query, setQuery] = useState('');
  const [search, setSearch] = useState('');
  const [desk, setDesk] = useState<SupportDesk | null>(null);
  const [items, setItems] = useState<HelpRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [open, setOpen] = useState<HelpRow | null>(null);
  const [draft, setDraft] = useState<HelpArticleDraft | null>(null);
  const [notice, setNotice] = useState('');
  const asked = useRef(0);
  const drafts = useRef(new Map<string, string>()).current;

  // typing searches a moment after it stops, on the server
  useEffect(() => {
    const timer = window.setTimeout(() => setSearch(query.trim()), 300);
    return () => window.clearTimeout(timer);
  }, [query]);
  const load = useCallback((offset = 0, quiet = false) => {
    const turn = ++asked.current;
    if (!quiet) setLoading(true);
    listSupportDesk({ view, status: view === 'participants' ? status : '', companyId, q: search, offset }).then(loaded => {
      if (turn !== asked.current) return;
      setDesk(loaded);
      setItems(current => (offset > 0 ? followed(current, loaded.items) : quiet ? refreshed(current, loaded.items) : loaded.items));
      setError('');
      setLoading(false);
    }, (failure: unknown) => { if (turn === asked.current && !quiet) { setError(sayError(failure)); setLoading(false); } });
  }, [view, status, companyId, search]);
  useEffect(() => {
    load();
    // what arrives meanwhile comes by itself
    const timer = window.setInterval(() => { if (!document.hidden) load(0, true); }, EVERY);
    return () => window.clearInterval(timer);
  }, [load]);
  useEffect(() => {
    if (!notice) return undefined;
    const timer = window.setTimeout(() => setNotice(''), 4000);
    return () => window.clearTimeout(timer);
  }, [notice]);

  const choose = (next: View) => { if (next !== view) { setView(next); setItems([]); setOpen(null); setStatus(''); } };
  const changed = () => { load(0, true); window.dispatchEvent(new Event(supportChanged)); };
  return (
    <section aria-label="Suporte às empresas" className="grid h-[calc(100dvh-16.5rem)] min-h-128 grid-cols-[24rem_minmax(0,1fr)] overflow-hidden rounded-xl bg-card shadow-card max-[980px]:h-[calc(100dvh-13rem)] max-[980px]:grid-cols-1">
      <div className={cn('flex min-h-0 min-w-0 flex-col border-r border-border max-[980px]:border-r-0', open && 'max-[980px]:hidden')}>
        <div aria-label="Quais pedidos ver" className="grid grid-cols-2 gap-1 border-b border-border p-2" role="group">
          {views.map(({ id, label }) => {
            const count = desk?.counts[id] ?? 0;
            return (
              <button aria-pressed={view === id} className={cn('m-0 flex min-h-9 cursor-pointer items-center justify-between gap-2 rounded-lg border-0 bg-transparent px-3 text-left text-[0.8125rem] font-semibold text-muted-foreground transition-colors hover:bg-accent focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring',
                view === id && 'bg-accent text-accent-foreground')} key={id} onClick={() => choose(id)} type="button">
                {label}
                {count > 0 && <span className={cn('min-w-5 rounded-full px-1.5 py-0.5 text-center text-[0.6875rem] leading-none font-bold tabular-nums', id === 'waiting' ? 'bg-signal text-on-signal' : 'bg-muted text-muted-foreground')}>{count > 99 ? '99+' : count}</span>}
              </button>
            );
          })}
        </div>
        <div className="grid gap-2 border-b border-border p-2">
          <label className="relative m-0 flex items-center text-muted-foreground">
            <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
            <input aria-label="Buscar nos pedidos" className="m-0 h-9 w-full rounded-lg border border-border bg-card pr-3 pl-9 font-sans text-sm text-foreground outline-none placeholder:text-muted-foreground focus:border-primary"
              onChange={event => setQuery(event.target.value)} placeholder="Buscar por nome ou palavra" type="search" value={query} />
          </label>
          {((desk?.companies.length ?? 0) > 1 || view === 'participants') && (
            <div className="flex gap-2">
              {(desk?.companies.length ?? 0) > 1 && <NativeSelect aria-label="Empresa" onChange={event => { setCompanyId(event.target.value); setItems([]); setOpen(null); }} value={companyId}>
                <option value="">Todas as empresas</option>
                {desk?.companies.map(company => <option data-no-translate key={company.id} value={company.id}>{company.name}</option>)}
              </NativeSelect>}
              {view === 'participants' && <NativeSelect aria-label="Situação" onChange={event => { setStatus(event.target.value as HelpStatus | ''); setItems([]); }} value={status}>
                {situations.map(item => <option key={item.id} value={item.id}>{item.label}</option>)}
              </NativeSelect>}
            </div>
          )}
        </div>
        <div className="flex min-h-0 flex-1 flex-col overflow-y-auto [scrollbar-width:thin]">
          {error && items.length === 0 ? <Failure onRetry={() => load()}>{error}</Failure>
            : items.length === 0 ? <Empty>{loading ? 'Carregando…' : search ? 'Nada encontrado com essa busca.' : views.find(item => item.id === view)?.empty}</Empty>
              : <>
                  <ul className={cn('m-0 list-none p-0 transition-opacity', loading && 'opacity-60')}>
                    {items.map(row => <li key={row.id}><QueueRow current={open?.id === row.id} onOpen={() => setOpen(row)} row={row} status={view === 'participants'} /></li>)}
                  </ul>
                  {desk?.more && <Button className="m-3 self-center" disabled={loading} onClick={() => load(items.length)} size="sm" variant="outline">Ver mais</Button>}
                </>}
        </div>
      </div>
      <div className={cn('flex min-h-0 min-w-0 flex-col', !open && 'max-[980px]:hidden')}>
        {open
          ? <HelpConversation drafts={drafts} id={open.id} key={open.id} onChanged={changed} talk={operationTalk}>
              {(thread, act, busy) => <Strip busy={busy} notice={notice} onBack={() => setOpen(null)} onClose={() => void act(operationTalk.close)} onFaq={() => setDraft(draftOf(thread))} thread={thread} />}
            </HelpConversation>
          : <div className="m-auto grid max-w-72 justify-items-center gap-3 px-4 text-center">
              <span aria-hidden="true" className="grid size-14 place-items-center rounded-full bg-forest text-signal"><Headset className="size-6" /></span>
              <p className="m-0 text-sm leading-relaxed text-muted-foreground">Escolha um pedido para ler a conversa. Você responde como Equipe SIPAT Online.</p>
            </div>}
      </div>
      {draft && <FaqDialog draft={draft} onClose={() => setDraft(null)} onSaved={() => { setDraft(null); setNotice('Pergunta frequente guardada.'); changed(); }} />}
    </section>
  );
}

/** Who asked and what can be done with it. Of a person's request, the operation only reads: their administration answers. */
function Strip({ thread, busy, notice, onBack, onClose, onFaq }: { thread: HelpThread; busy: boolean; notice: string; onBack: () => void; onClose: () => void; onFaq: () => void }) {
  return (
    <header className="grid gap-2.5 border-b border-border px-5 py-3.5 max-[980px]:px-4">
      <div className="flex flex-wrap items-start justify-between gap-x-4 gap-y-2">
        <div className="flex min-w-0 items-start gap-2">
          <Button aria-label="Voltar aos pedidos" className="-ml-2 hidden max-[980px]:inline-flex" onClick={onBack} size="icon-sm" variant="ghost"><ArrowLeft aria-hidden="true" /></Button>
          <div className="grid min-w-0 gap-0.5">
            <strong className="text-[0.9375rem] leading-snug font-semibold wrap-anywhere" data-no-translate="name">{thread.requester}</strong>
            <span className="text-xs text-muted-foreground wrap-anywhere" data-no-translate>{[thread.company, thread.unit, thread.sector].filter(Boolean).join(' · ')}</span>
          </div>
        </div>
        <div className="flex flex-wrap items-center gap-1.5">
          <span className="rounded-full bg-muted px-2 py-0.5 text-xs font-semibold text-muted-foreground">{subjectOf(thread.subject).name}</span>
          {thread.canAnswer && <StatusPill asking={false} status={thread.status} />}
        </div>
      </div>
      <Context thread={thread} />
      {thread.origin && <p className="m-0 rounded-lg bg-muted px-3 py-2 text-[0.8125rem] leading-snug wrap-anywhere">Sobre o pedido de <strong data-no-translate="name">{thread.origin.requester}</strong>: “<span data-no-translate>{thread.origin.excerpt}</span>”</p>}
      {!thread.canAnswer && (
        <p className="m-0 flex flex-wrap items-center gap-x-3 gap-y-1 rounded-lg bg-warning-soft px-3 py-2 text-[0.8125rem] font-medium text-warning">
          <span className="min-w-0 flex-1 basis-64">Quem responde é a administração da empresa. Para responder por ela, abra a empresa e use o chat de lá.</span>
          <Link className="font-semibold text-inherit underline underline-offset-2" to={`/platform/companies/${thread.companyId}`}>Abrir a empresa</Link>
        </p>
      )}
      <div className="flex flex-wrap items-center gap-1.5">
        {thread.articleId
          ? <span className="inline-flex min-h-8 items-center gap-1.5 text-[0.8125rem] font-semibold text-success"><Check aria-hidden="true" className="size-4" />Já virou pergunta frequente</span>
          : <StripButton icon={BookPlus} onClick={onFaq}>Virar pergunta frequente</StripButton>}
        {thread.canAnswer && thread.status !== 'closed' && <StripButton disabled={busy} icon={Check} onClick={onClose}>Encerrar</StripButton>}
        {notice && <span className="text-[0.8125rem] font-medium text-success motion-safe:animate-arrive" role="status">{notice}</span>}
      </div>
    </header>
  );
}
