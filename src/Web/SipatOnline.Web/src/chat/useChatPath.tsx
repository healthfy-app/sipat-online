import { useCallback, useState } from 'react';
import type { ChatState, HelpThread } from '@/api';
import type { Heading, Place } from './chatPlace';
import { askKind, supportKind } from './help/kinds';
import { subjectOf } from './help/subjects';

/** The way walked inside the chat, the place it leaves on screen and what the conversation there says of itself. */
export function useChatPath(state: ChatState | null, refresh: () => Promise<unknown>) {
  const [path, setPath] = useState<Place[]>([]);
  const [heading, setHeading] = useState<Heading | null>(null);

  // who has nothing here but the help starts on it
  const alone = state !== null && !state.available && !state.help.answers;
  const place: Place = path.at(-1) ?? (alone ? { at: 'ask' } : { at: 'list' });

  const go = useCallback((next: Place, instead = false) => { setHeading(null); setPath(current => [...(instead ? current.slice(0, -1) : current), next]); }, []);
  const back = () => { setHeading(null); setPath(current => current.slice(0, -1)); void refresh(); };
  /** The conversation says who it is with once it knows. */
  const name = useCallback((thread: HelpThread) => {
    const place = [thread.unit, thread.sector].filter(Boolean).join(' · ');
    setHeading(thread.asking
      ? { title: subjectOf(thread.subject).name, subtitle: thread.origin ? `Sobre o pedido de ${thread.origin.requester}` : thread.toOperation ? supportKind.title : askKind.subtitle }
      : { title: <span data-no-translate="name">{thread.requester}</span>, subtitle: place ? <span data-no-translate>{place}</span> : subjectOf(thread.subject).name });
  }, []);

  return { path, place, alone, heading, go, back, name };
}
