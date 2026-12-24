import { CornerUpLeft, MessageSquareReply } from 'lucide-react';
import { useCallback, useEffect, useId, useRef, useState } from 'react';
import { useLocation } from 'react-router-dom';
import type { HelpArticle, HelpRow, HelpThread } from '@/api';
import { Button } from '@/components/ui/button';
import { cascade } from '@/ui/motion';
import { cn } from '@/lib/utils';
import { FaqList } from './FaqList';
import { HelpConversation } from './HelpConversation';
import { lastOf, MAXIMUM, thisDevice } from './helpText';
import { AskedRow, Failure, mark, StatusPill, StripButton } from './HelpPieces';
import type { AskKind } from './kinds';
import { subjectOf } from './subjects';
import { sayError } from '@/lib/errorMessage';

const title = 'm-0 text-[0.9375rem] leading-snug font-semibold';

/**
 * The first screen of who asks: what it can be about, what they already asked and the frequent questions. An answer not
 * read comes before everything.
 */
export function AskHome({ kind, version, operation = false, onNew, onOpen }: {
  kind: AskKind;
  /** Changes when there is something new: the lists are asked for again. */
  version: string;
  /** The operation, inside the company, reads what it asked; it does not ask. */
  operation?: boolean;
  onNew: (subject: string) => void;
  onOpen: (id: number) => void;
}) {
  const [home, setHome] = useState<{ faq: HelpArticle[]; requests: HelpRow[] } | null>(null);
  const [error, setError] = useState('');
  const load = useCallback(() => {
    let current = true;
    kind.load().then(loaded => { if (current) { setHome(loaded); setError(''); } }, (failure: unknown) => { if (current) setError(sayError(failure)); });
    return () => { current = false; };
  }, [kind]);
  useEffect(load, [load, version]);

  if (!home) return error ? <Failure onRetry={() => { setError(''); load(); }}>{error}</Failure> : <p className="m-auto text-sm text-muted-foreground">Carregando…</p>;
  // what the company has not read yet is no news for the operation, which wrote it
  const requests = operation ? home.requests.map(row => ({ ...row, unread: false })) : home.requests;
  const news = requests.some(row => row.unread);
  const asked = requests.length > 0 && (
    <section aria-label={kind.yours} className="grid gap-2 pt-4">
      <h3 className={cn(title, 'px-4')}>{kind.yours}</h3>
      {/* the last line needs no edge: what comes after brings its own */}
      <ul className="m-0 list-none border-t border-border p-0 [&>li:last-child>button]:border-b-0">{requests.map(row => <li key={row.id}><AskedRow onOpen={() => onOpen(row.id)} row={row} /></li>)}</ul>
    </section>
  );
  return (
    <div className="flex flex-1 flex-col divide-y divide-border overflow-y-auto [scrollbar-width:thin]">
      {(news || operation) && asked}
      {operation && !asked && <p className="m-auto max-w-64 px-4 py-10 text-center text-sm text-muted-foreground">Esta empresa ainda não pediu suporte.</p>}
      {!operation && (
        <section aria-label={kind.question} className="grid gap-3 px-4 py-4">
          <h3 className={title}>{kind.question}</h3>
          <ul className={cn('m-0 grid list-none grid-cols-2 gap-2 p-0', cascade)}>
            {kind.subjects.map(({ id, name, hint, icon: Icon }) => (
              <li className="contents" key={id}>
                <button className="m-0 grid cursor-pointer content-start gap-2 rounded-2xl border border-border bg-card p-3 text-left transition-[border-color,box-shadow,transform] duration-200 ease-out-soft hover:border-[#14694b]/40 hover:shadow-card active:scale-[0.98] focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-ring"
                  onClick={() => onNew(id)} type="button">
                  <span aria-hidden="true" className={cn(mark, 'size-9 rounded-[0.625rem]')}><Icon className="size-4.5" /></span>
                  <span className="grid gap-0.5">
                    <strong className="text-sm leading-tight font-semibold text-foreground">{name}</strong>{' '}
                    <span className="text-xs leading-snug text-muted-foreground">{hint}</span>
                  </span>
                </button>
              </li>
            ))}
          </ul>
        </section>
      )}
      {!news && !operation && asked}
      {!operation && home.faq.length > 0 && (
        <section aria-label="Perguntas frequentes" className="grid gap-2.5 px-4 py-4">
          <h3 className={title}>Perguntas frequentes</h3>
          <FaqList items={home.faq} />
        </section>
      )}
    </div>
  );
}

/** A new request: what may already answer it, and what happened in the person's own words. */
export function NewRequest({ kind, subject, start = '', originId, drafts, onSent }: {
  kind: AskKind;
  subject: string;
  drafts: Map<string, string>;
  /** What is already written: the person's words, when the administration asks for support about them. */
  start?: string;
  originId?: number;
  onSent: (thread: HelpThread) => void;
}) {
  const field = useId();
  const { pathname } = useLocation();
  const chosen = subjectOf(subject, kind.subjects);
  const [faq, setFaq] = useState<HelpArticle[]>([]);
  const place = `new:${kind.id}:${subject}:${originId ?? ''}`;
  const [text, setText] = useState(() => drafts.get(place) ?? start);
  useEffect(() => { if (text) drafts.set(place, text); else drafts.delete(place); }, [drafts, place, text]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const box = useRef<HTMLTextAreaElement>(null);
  useEffect(() => {
    let current = true;
    kind.load().then(loaded => { if (current) setFaq(loaded.faq.filter(item => item.subject === subject)); }, () => undefined);
    return () => { current = false; };
  }, [kind, subject]);
  // the cursor waits after what is already written
  useEffect(() => { const area = box.current; if (area && start) { area.focus(); area.setSelectionRange(area.value.length, area.value.length); } }, [start]);

  const send = async () => {
    if (busy || !text.trim()) return;
    setBusy(true);
    setError('');
    try {
      const thread = await kind.open({ subject, text: text.trim(), page: pathname, device: thisDevice(), originId: originId ?? null });
      drafts.delete(place);
      onSent(thread);
    } catch (failure) { setError(sayError(failure)); setBusy(false); }
  };

  const Icon = chosen.icon;
  return (
    <form className="flex flex-1 flex-col overflow-hidden" onSubmit={event => { event.preventDefault(); void send(); }}>
      <div className="flex flex-1 flex-col gap-4 overflow-y-auto p-4 [scrollbar-width:thin] motion-safe:animate-arrive">
        <div className="flex items-center gap-3">
          <span aria-hidden="true" className={cn(mark, 'size-10 rounded-[0.625rem]')}><Icon className="size-5" /></span>
          <span className="grid gap-0.5"><strong className="text-[0.9375rem] leading-tight font-semibold">{chosen.name}</strong><span className="text-[0.8125rem] text-muted-foreground">{chosen.hint}</span></span>
        </div>
        {faq.length > 0 && (
          <section aria-label="Veja se isto resolve" className="grid gap-2">
            <h3 className={title}>Veja se isto resolve</h3>
            <FaqList items={faq} />
          </section>
        )}
        <div className="grid gap-2">
          <label className={title} htmlFor={field}>Conte o que aconteceu</label>
          <textarea className="m-0 field-sizing-content max-h-72 min-h-32 w-full resize-none rounded-2xl [scrollbar-width:thin] border border-input bg-card px-3.5 py-3 font-sans text-[0.9375rem] leading-normal text-foreground outline-none placeholder:text-muted-foreground focus:border-primary focus:shadow-[0_0_0_3px_color-mix(in_srgb,var(--color-primary)_15%,transparent)]"
            id={field} maxLength={MAXIMUM} onChange={event => setText(event.target.value)} placeholder={chosen.ask} ref={box} value={text} />
          <p className="m-0 text-xs leading-relaxed text-muted-foreground">{kind.reads} Vai junto a página em que você está e o seu aparelho ({thisDevice()}).</p>
        </div>
      </div>
      {error && <p className="m-0 border-t border-border bg-warning-soft px-4 py-2 text-[0.8125rem] text-warning" role="alert">{error}</p>}
      <div className="border-t border-border p-3">
        <Button className="w-full bg-[#14694b] text-white hover:bg-[#0f5a40]" disabled={busy || text.trim().length === 0} size="lg" type="submit">{busy ? 'Enviando…' : 'Enviar pedido'}</Button>
      </div>
    </form>
  );
}

/** What was asked, for who asked it: how it is going, the conversation, and the end of it. */
export function AskedConversation({ kind, id, drafts, onThread, onChanged, onOrigin }: {
  kind: AskKind;
  id: number;
  drafts: Map<string, string>;
  onThread: (thread: HelpThread) => void;
  onChanged: () => void;
  /** Goes to the person's request the support was about, with something already written. */
  onOrigin?: (id: number, draft?: string) => void;
}) {
  return (
    <HelpConversation drafts={drafts} id={id} key={id} onChanged={onChanged} onThread={onThread} talk={kind.talk}>
      {(thread, act, busy) => {
        const said = lastOf(thread.messages, item => item.side === 'operation');
        const first = thread.origin?.requester ?? '';
        return (
          <div className="grid gap-2 border-b border-border px-4 py-2.5">
            <div className="flex min-h-8 flex-wrap items-center justify-between gap-2">
              <StatusPill asking={thread.asking} status={thread.status} />
              {thread.status !== 'closed' && <StripButton disabled={busy} onClick={() => void act(kind.talk.close)}>{thread.asking ? 'Já resolvi' : 'Encerrar'}</StripButton>}
            </div>
            {thread.origin && onOrigin && (
              <div className="flex flex-wrap gap-1.5">
                <StripButton icon={CornerUpLeft} onClick={() => onOrigin(thread.origin!.id)}>Ver o pedido de {first}</StripButton>
                {said && <StripButton icon={MessageSquareReply} onClick={() => onOrigin(thread.origin!.id, said.body)}>Responder a {first} com este texto</StripButton>}
              </div>
            )}
          </div>
        );
      }}
    </HelpConversation>
  );
}
