import { useEffect, useId, useLayoutEffect, useRef, useState, type ReactNode, type UIEvent } from 'react';
import type { HelpThread } from '@/api';
import { Composer } from '../parts';
import { HelpMessages } from './HelpMessages';
import { MAXIMUM } from './helpText';
import type { HelpTalk } from './kinds';
import { useHelpThread, type HelpAct } from './useHelpThread';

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
  const [text, setText] = useState(() => draft ?? drafts?.get(`${id}`) ?? '');
  useEffect(() => { if (text) drafts?.set(`${id}`, text); else drafts?.delete(`${id}`); }, [drafts, id, text]);
  const list = useRef<HTMLDivElement>(null);
  const stick = useRef(true);
  const { thread, busy, error, act, answer } = useHelpThread(id, talk, onThread, onChanged);

  const send = () => act(async request => {
    const next = await talk.send(request, text.trim());
    stick.current = true;
    setText('');
    return next;
  });

  // what is on the screen is read; the newest message stays in sight unless the person scrolled up to read
  const newest = thread?.messages.at(-1)?.id ?? 0;
  useLayoutEffect(() => { if (stick.current && list.current) list.current.scrollTop = list.current.scrollHeight; }, [newest]);
  const scrolled = (event: UIEvent<HTMLDivElement>) => { const box = event.currentTarget; stick.current = box.scrollHeight - box.scrollTop - box.clientHeight < 80; };

  const writes = thread !== null && (thread.asking || thread.canAnswer);
  return (
    <>
      {thread && children?.(thread, act, busy)}
      <HelpMessages loading={thread === null && !error} onScroll={scrolled} ref={list} thread={thread} waiting={!!thread?.asking && thread.status === 'waiting' && answer === 0} />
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
