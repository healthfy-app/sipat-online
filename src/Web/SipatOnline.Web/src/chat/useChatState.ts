import { useCallback, useState } from 'react';
import { getChatState, partnerActing, readsChatOnly, type ChatState } from '@/api';
import { noHelp } from './chatHelp';

/** What the server says of the chat now; `refresh` asks it again. Null until it answers. */
export function useChatState() {
  const [state, setState] = useState<ChatState | null>(null);
  const refresh = useCallback(() => getChatState().then(next => setState({ ...next, help: readsChatOnly() && !partnerActing() ? noHelp : next.help ?? noHelp }), () => undefined), []);
  return { state, refresh };
}
