import { Flag, MoreHorizontal, Trash2, VolumeX, X } from 'lucide-react';
import { useLayoutEffect, useRef, useState } from 'react';
import { getChatMessages, readsChatOnly, removeChatMessage, reportChatMessage, sendChatMessage, setChatMuted, type ChatGroup, type ChatState } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { Bubble, Composer, DayMark, ground, sameDay } from './parts';
import { hidesAtOnce, reportKinds } from './reportKinds';
import { useGroupMessages } from './useGroupMessages';
import { sayError as message } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';


export function Conversation({ group, state }: { group: ChatGroup; state: ChatState }) {
  const [text, setText] = useState('');
  const [sending, setSending] = useState(false);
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
    const page = await getChatMessages(group.id, { before: messages[0].id });
    merge(page.messages);
    setMore(page.more);
    requestAnimationFrame(() => { if (list.current) list.current.scrollTop = list.current.scrollHeight - height; });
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

  return (
    <>
      <div aria-live="polite" className={ground}
        onScroll={event => { const box = event.currentTarget; stick.current = box.scrollHeight - box.scrollTop - box.clientHeight < 80; }} ref={list}>
        {messages === null && !error && <p className="m-auto text-sm text-muted-foreground">Carregando as mensagens…</p>}
        {messages?.length === 0 && <p className="m-auto max-w-56 text-center text-sm text-muted-foreground">{readsChatOnly() ? 'Ninguém escreveu aqui ainda.' : 'Ninguém escreveu aqui ainda. Comece a conversa.'}</p>}
        {more && <Button className="mx-auto mb-2" onClick={() => void older()} size="sm" variant="outline">Ver mensagens anteriores</Button>}
        {messages?.map((item, index) => {
          const previous = messages[index - 1];
          const first = !previous || previous.authorId !== item.authorId || previous.fromOperation !== item.fromOperation || !sameDay(previous.sentAt, item.sentAt);
          return (
            <div className="contents" key={item.id}>
              {(!previous || !sameDay(previous.sentAt, item.sentAt)) && <DayMark at={item.sentAt} />}
              <Bubble author={item.author} body={item.body} first={first} mine={item.mine} operation={item.fromOperation} picture={item.picture} removed={item.removed} sentAt={item.sentAt}>
                {!item.removed && !readsChatOnly() && (
                  <button aria-expanded={selected === item.id} aria-label={`Opções da mensagem de ${item.mine ? 'você' : item.author}`}
                    className="grid size-8 shrink-0 cursor-pointer place-items-center self-center rounded-full border-0 bg-transparent p-0 text-ink-soft transition-colors hover:bg-white hover:text-moss-757 focus-visible:opacity-100 focus-visible:outline-2 focus-visible:outline-ring"
                    onClick={() => setSelected(selected === item.id ? null : item.id)} type="button">
                    <MoreHorizontal aria-hidden="true" className="size-4" />
                  </button>
                )}
              </Bubble>
              {selected === item.id && (
                <div className={cn('mt-1 flex flex-wrap gap-1.5 motion-safe:animate-arrive', item.mine ? 'justify-end' : 'pl-11')}>
                  {(item.mine || (item.mayModerate ?? state.moderates)) && (
                    <Button onClick={() => void act(() => removeChatMessage(item.id), () => merge([], [item.id]))} size="sm" variant="destructive"><Trash2 aria-hidden="true" />{item.mine ? 'Apagar' : 'Remover'}</Button>
                  )}
                  {!item.mine && !(item.mayModerate ?? state.moderates) && (
                    <><span className="flex w-full items-center gap-1 text-xs font-semibold text-muted-foreground"><Flag aria-hidden="true" className="size-3.5" />Denunciar por:</span>{reportKinds.map(([kind, label]) => <Button key={kind} onClick={() => void act(() => reportChatMessage(item.id, kind), () => { if (hidesAtOnce(kind)) merge([], [item.id]); setError('Denúncia enviada. Seu nome não é mostrado a ninguém.'); })} size="sm" variant="outline">{label}</Button>)}</>
                  )}
                  {(item.mayMute ?? (!item.mine && state.moderates && !item.fromOperation)) && (
                    <Button onClick={() => void act(() => setChatMuted(item.authorId, true, 'Silenciado a partir de uma mensagem'), () => setSilenced({ id: item.authorId, name: item.author }))} size="sm" variant="outline"><VolumeX aria-hidden="true" />Silenciar</Button>
                  )}
                </div>
              )}
            </div>
          );
        })}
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
