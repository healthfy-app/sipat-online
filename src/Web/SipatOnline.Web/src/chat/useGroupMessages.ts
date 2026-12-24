import { useCallback, useEffect, useRef, useState } from 'react';
import { getChatMessages, markChatRead, type ChatGroup, type ChatMessage, type ChatState } from '@/api';
import { sayError as message } from '@/lib/errorMessage';

const OPEN_EVERY = 4_000;
/** How many messages back each look asks again, so one saved out of order is not skipped; repeated ones merge by id. */
const OVERLAP = 20;

/** The messages of the group on screen: the last ones, then what arrives, asked every few seconds; what is shown is marked read. */
export function useGroupMessages(group: ChatGroup, state: ChatState, onError: (error: string) => void) {
  const [messages, setMessages] = useState<ChatMessage[] | null>(null);
  const [more, setMore] = useState(false);
  // the newest message the server has sent in this group: one's own message does not move it, or what the others sent
  // just before it would never be asked for
  const last = useRef(0);

  const merge = useCallback((arrived: ChatMessage[], removed: number[] = []) => {
    setMessages(current => {
      const known = new Map((current ?? []).map(item => [item.id, item]));
      for (const item of arrived) known.set(item.id, item);
      for (const id of removed) {
        const item = known.get(id);
        if (item && !item.removed) known.set(id, { ...item, removed: true, body: item.mayModerate ?? state.moderates ? item.body : null });
      }
      return [...known.values()].sort((a, b) => a.id - b.id);
    });
  }, [state.moderates]);

  useEffect(() => {
    let alive = true;
    const heard = (arrived: ChatMessage[]) => { for (const item of arrived) last.current = Math.max(last.current, item.id); };
    last.current = 0;
    getChatMessages(group.id).then(page => { if (alive) { heard(page.messages); merge(page.messages); setMore(page.more); } }, failure => { if (alive) onError(message(failure)); });
    const timer = window.setInterval(() => {
      if (document.hidden) return;
      // a few messages back each time: one numbered first may be saved after a later one, and comes on the next look
      getChatMessages(group.id, { after: Math.max(0, last.current - OVERLAP) })
        .then(page => { if (alive) { heard(page.messages); merge(page.messages, page.removed); } }, () => undefined);
    }, OPEN_EVERY);
    return () => { alive = false; window.clearInterval(timer); };
  }, [group.id, merge, onError]);

  const newest = messages && messages.length > 0 ? messages[messages.length - 1].id : 0;
  useEffect(() => { if (newest > 0) void markChatRead(group.id, newest).catch(() => undefined); }, [group.id, newest]);

  return { messages, more, setMore, newest, merge };
}
