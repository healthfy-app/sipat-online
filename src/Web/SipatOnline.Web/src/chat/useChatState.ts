import { useCallback, useRef, useState } from 'react';
import { getChatState, partnerActing, readsChatOnly, type ChatState } from '@/api';
import { noHelp } from './chatHelp';

/** What the server says of the chat now; `refresh` asks it again. Null until it answers. */
export function useChatState() {
  const [state, setState] = useState<ChatState | null>(null);
  // a slow answer never lands over one asked after it
  const turn = useRef(0);
  const refresh = useCallback(() => {
    const mine = ++turn.current;
    return getChatState().then(next => {
      if (mine === turn.current) setState({ ...next, help: readsChatOnly() && !partnerActing() ? noHelp : next.help ?? noHelp });
    }, () => undefined);
  }, []);
  return { state, refresh };
}
