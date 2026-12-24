import { useCallback, useEffect, useId, useLayoutEffect, useRef, useState, type ReactNode } from 'react';
import type { HelpThread } from '@/api';
import { Bubble, Composer, DayMark, ground, sameDay } from '../parts';
import { lastOf, MAXIMUM } from './helpText';
import type { HelpTalk } from './kinds';
import { sayError } from '@/lib/errorMessage';
import { useWhileSeen } from '@/lib/useWhileSeen';

const EVERY = 5_000;

/** What a screen does with the request it is showing: run something on it that gives it back changed. */
type HelpAct = (work: (id: number) => Promise<HelpThread>) => Promise<void>;

/**
 * The conversation of a request, as any conversation of the chat: my side on the right, the other on the left. While it
 * is on the screen it asks for what came every few seconds, and says what was read. Give it the request as `key`.
 */
export function HelpConversation({ id, talk, draft, drafts, onThread, onChanged, children }: {
  id: number;
  talk: HelpTalk;
  /** What is already written when it opens, whatever was there. */
  draft?: string;
  /** What was being written in each request: leaving one and coming back does not lose it. */
  drafts?: Map<string, string>;
  /** The request as it is now. */
  onThread?: (thread: HelpThread) => void;
  /** Something was sent, read or ended here: what is new may have changed. */
  onChanged?: () => void;
  /** What stands over the messages: what it is about, and what can be done with it. */
  children?: (thread: HelpThread, act: HelpAct, busy: boolean) => ReactNode;
}) {
  const field = useId();
  const [thread, setThread] = useState<HelpThread | null>(null);
  const [text, setText] = useState(() => draft ?? drafts?.get(`${id}`) ?? '');
  useEffect(() => { if (text) drafts?.set(`${id}`, text); else drafts?.delete(`${id}`); }, [drafts, id, text]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const list = useRef<HTMLDivElement>(null);
  const stick = useRef(true);
  // an answer that left the server before something was sent here does not put the old conversation back
  const turn = useRef(0);
  const read = useRef(0);
  const tell = useRef({ onThread, onChanged });
  tell.current = { onThread, onChanged };

  const take = useCallback((next: HelpThread) => { setThread(next); tell.current.onThread?.(next); }, []);
  const load = useCallback(async (quiet: boolean) => {
    const mine = turn.current;
    try {
      const next = await talk.get(id);
      if (mine === turn.current) { take(next); if (!quiet) setError(''); }
    } catch (failure) { if (!quiet && mine === turn.current) setError(sayError(failure)); }
  }, [id, talk, take]);
  useEffect(() => { void load(false); return () => { turn.current += 1; }; }, [load]);
  // what is being sent now comes back with the conversation: an older one read meanwhile would take it off the screen
  useWhileSeen(() => load(true), busy ? null : EVERY);

  const act: HelpAct = async work => {
    if (busy) return;
    turn.current += 1;
    setBusy(true);
    setError('');
    try { take(await work(id)); tell.current.onChanged?.(); } catch (failure) { setError(sayError(failure)); } finally { setBusy(false); }
  };
  const send = () => act(async request => {
    const next = await talk.send(request, text.trim());
    stick.current = true;
    setText('');
    return next;
  });

  // what is on the screen is read; the newest message stays in sight unless the person scrolled up to read
  const newest = thread?.messages.at(-1)?.id ?? 0;
  useLayoutEffect(() => { if (stick.current && list.current) list.current.scrollTop = list.current.scrollHeight; }, [newest]);
  const answer = thread?.asking ? lastOf(thread.messages, item => item.side !== 'requester')?.id ?? 0 : 0;
  useEffect(() => {
    if (!talk.read || answer <= read.current) return;
    read.current = answer;
    talk.read(id, answer).then(() => tell.current.onChanged?.(), () => { read.current = 0; });
  }, [talk, id, answer]);

  const writes = thread !== null && (thread.asking || thread.canAnswer);
  return (
    <>
      {thread && children?.(thread, act, busy)}
      <div aria-live="polite" className={ground} onScroll={event => { const box = event.currentTarget; stick.current = box.scrollHeight - box.scrollTop - box.clientHeight < 80; }} ref={list}>
        {thread === null && !error && <p className="m-auto text-sm text-muted-foreground">Carregando a conversa…</p>}
        {thread?.messages.map((item, index) => {
          const previous = thread.messages[index - 1];
          const own = thread.asking ? item.side === 'requester' : item.side !== 'requester';
          const newDay = !previous || !sameDay(previous.sentAt, item.sentAt);
          return (
            <div className="contents" key={item.id}>
              {newDay && <DayMark at={item.sentAt} />}
              <Bubble author={item.author} body={item.body} by={item.mine ? null : item.by ?? item.author}
                first={newDay || previous.author !== item.author || previous.side !== item.side || previous.by !== item.by} mine={own} operation={item.side === 'operation'} picture={item.picture} sentAt={item.sentAt} />
            </div>
          );
        })}
        {thread?.asking && thread.status === 'waiting' && answer === 0 && (
          <p className="mx-auto mt-3 mb-1 max-w-72 rounded-xl bg-white/70 px-3.5 py-2.5 text-center text-[0.8125rem] leading-snug text-moss-639 motion-safe:animate-arrive">Pedido enviado. Pode fechar o chat: quando responderem, um número aparece na bolinha.</p>
        )}
      </div>
      {error && <p className="m-0 border-t border-border bg-warning-soft px-4 py-2 text-[0.8125rem] text-warning" role="alert">{error}</p>}
      {writes && thread.status === 'closed' && (
        <p className="m-0 border-t border-border px-4 pt-3 text-center text-[0.8125rem] text-muted-foreground" role="status">Este pedido foi encerrado. Escreva de novo para reabrir.</p>
      )}
      {writes && (
        <Composer id={field} label="Mensagem" maximum={MAXIMUM} onSend={() => void send()} onText={setText} sending={busy} text={text}
          placeholder={thread.asking ? 'Escreva uma mensagem' : `Responder a ${thread.requester.trim().split(' ')[0]}`} />
      )}
    </>
  );
}
