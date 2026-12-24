import type { Ref, UIEvent } from 'react';
import type { HelpThread } from '@/api';
import { Bubble, DayMark, ground, sameDay } from '../parts';

/** The messages of a request: my side on the right, the other on the left. */
export function HelpMessages({ thread, loading, waiting, ref, onScroll }: {
  thread: HelpThread | null;
  loading: boolean;
  /** Who asked is still to be answered for the first time. */
  waiting: boolean;
  ref: Ref<HTMLDivElement>;
  onScroll: (event: UIEvent<HTMLDivElement>) => void;
}) {
  return (
    <div aria-live="polite" className={ground} onScroll={onScroll} ref={ref}>
      {loading && <p className="m-auto text-sm text-muted-foreground">Carregando a conversa…</p>}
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
      {waiting && (
        <p className="mx-auto mt-3 mb-1 max-w-72 rounded-xl bg-white/70 px-3.5 py-2.5 text-center text-[0.8125rem] leading-snug text-moss-639 motion-safe:animate-arrive">Pedido enviado. Pode fechar o chat: quando responderem, um número aparece na bolinha.</p>
      )}
    </div>
  );
}
