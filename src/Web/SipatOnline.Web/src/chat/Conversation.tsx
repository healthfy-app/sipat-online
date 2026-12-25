import { X } from 'lucide-react';
import { useLayoutEffect, useRef, useState } from 'react';
import { getChatMessages, readsChatOnly, sendChatMessage, setChatMuted, type ChatGroup, type ChatState } from '@/api';
import { Button } from '@/components/ui/button';
import { GroupMessage } from './GroupMessage';
import { Composer, ground } from './parts';
import { useGroupMessages } from './useGroupMessages';
import { sayError as message } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

export function Conversation({ group, state }: { group: ChatGroup; state: ChatState }) {
  const [text, setText] = useState('');
  const [sending, setSending] = useState(false);
  const [loadingOlder, setLoadingOlder] = useState(false);
  const [error, setError] = useState('');
  const [selected, setSelected] = useState<number | null>(null);
  const [silenced, setSilenced] = useState<{ id: string; name: string } | null>(null);
  const list = useRef<HTMLDivElement>(null);
  const stick = useRef(true);
  const { messages, more, setMore, newest, merge } = useGroupMessages(group, state, setError);

  // what is on screen is read; the newest message stays in sight unless the person scrolled up to read
  useLayoutEffect(() => { if (stick.current && list.current) list.current.scrollTop = list.current.scrollHeight; }, [newest]);

  const older = async () => {
    if (!messages?.length) return;
    const height = list.current?.scrollHeight ?? 0;
    stick.current = false;
    setError('');
    setLoadingOlder(true);
    try {
      const page = await getChatMessages(group.id, { before: messages[0].id });
      merge(page.messages);
      setMore(page.more);
      requestAnimationFrame(() => { if (list.current) list.current.scrollTop = list.current.scrollHeight - height; });
    } catch (failure) {
      setError(message(failure));
    } finally {
      setLoadingOlder(false);
    }
  };

  const send = async () => {
    const body = text.trim();
    if (!body || sending) return;
    setSending(true);
    setError('');
    try {
      const sent = await sendChatMessage(group.id, body);
      stick.current = true;
      merge([sent]);
      setText('');
    } catch (failure) {
      setError(message(failure));
    } finally {
      setSending(false);
    }
  };

  const act = async (action: () => Promise<unknown>, done?: () => void) => {
    setError('');
    try { await action(); done?.(); } catch (failure) { setError(message(failure)); }
    setSelected(null);
  };
  const tools = { act, merge, setSilenced, setError };

  return (
    <>
      <div aria-live="polite" className={ground}
        onScroll={event => { const box = event.currentTarget; stick.current = box.scrollHeight - box.scrollTop - box.clientHeight < 80; }} ref={list}>
        {messages === null && !error && <p className="m-auto text-sm text-muted-foreground">Carregando as mensagens…</p>}
        {messages?.length === 0 && <p className="m-auto max-w-56 text-center text-sm text-muted-foreground">{readsChatOnly() ? 'Ninguém escreveu aqui ainda.' : 'Ninguém escreveu aqui ainda. Comece a conversa.'}</p>}
        {more && <Button className="mx-auto mb-2" disabled={loadingOlder} onClick={() => void older()} size="sm" variant="outline">Ver mensagens anteriores</Button>}
        {messages?.map((item, index) => (
          <GroupMessage item={item} key={item.id} moderates={state.moderates} onToggle={() => setSelected(selected === item.id ? null : item.id)} open={selected === item.id} previous={messages[index - 1]} tools={tools} />
        ))}
      </div>
      {error && <p className="m-0 border-t border-border bg-warning-soft px-4 py-2 text-[0.8125rem] text-warning" role="status">{error}</p>}
      {silenced && (
        <div className="flex flex-wrap items-center gap-2 border-t border-border bg-warning-soft px-4 py-2 text-[0.8125rem] text-warning" role="status">
          <span className="min-w-0 flex-1"><span data-no-translate="name">{silenced.name}</span> não escreve mais no chat nem nos comentários. Depois, você libera em Moderação › Silenciados.</span>
          <Button onClick={() => void act(() => setChatMuted(silenced.id, false), () => setSilenced(null))} size="sm" variant="outline">Liberar</Button>
          <Button aria-label="Fechar o aviso" onClick={() => setSilenced(null)} size="icon-sm" variant="ghost"><X aria-hidden="true" /></Button>
        </div>
      )}
      {state.muted || readsChatOnly()
        ? <p className="m-0 border-t border-border px-4 py-3.5 text-center text-sm text-muted-foreground">Você pode ler, mas não pode escrever no chat.</p>
        : (
          <Composer id="chat-text" label="Mensagem" maximum={limits.chatMessage} onSend={() => void send()} onText={setText} placeholder="Escreva uma mensagem" sending={sending} text={text} />
        )}
    </>
  );
}
