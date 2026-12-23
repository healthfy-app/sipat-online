import { useEffect, useMemo, useState } from 'react';
import type { ChatState } from '@/api';
import { helpNews } from './chatHelp';
import { useChatSound } from './chatSound';
import { useChatPolling } from './useChatPolling';

const CLOSED_EVERY = 60_000;

/**
 * How the chat keeps up while the person does something else: it asks from time to time (every 15 seconds on its list,
 * once a minute closed or in a conversation, which asks for itself) and sounds when something arrives.
 * `viewing`: the group or the help on the screen.
 */
export function useChatAlerts({ state, open, reading, viewing, refresh }: {
  state: ChatState | null; open: boolean; reading: boolean; viewing: string | null; refresh: () => unknown;
}) {
  // the help sounds as a group does; before the notice of the groups is confirmed, it is the only one that does
  const heard = useMemo(() => state && {
    ...state, available: true, accepted: true,
    groups: [...(state.accepted || state.operation ? state.groups : []), { id: 'help', name: '', unread: helpNews(state), lastId: 0 }],
  }, [state]);
  const sound = useChatSound(heard, viewing);
  const [soundSaid, setSoundSaid] = useState('');
  const listening = sound.on && state !== null && (state.available || state.help.answers || state.help.open > 0);

  useChatPolling(refresh, open && !reading ? 15_000 : CLOSED_EVERY, listening, sound.leads);
  // what the bell did takes the place of the subtitle for a moment
  useEffect(() => {
    if (!soundSaid) return undefined;
    const timer = window.setTimeout(() => setSoundSaid(''), 2500);
    return () => window.clearTimeout(timer);
  }, [soundSaid]);

  const toggleSound = () => setSoundSaid(sound.toggle() ? 'Som ligado' : 'Som desligado');
  return { soundOn: sound.on, soundSaid, toggleSound };
}
