import type { MutableRefObject } from 'react';
import type { ChatState, HelpThread } from '@/api';
import { hasSupport } from './chatHelp';
import type { Place } from './chatPlace';
import { AskedConversation, AskHome, NewRequest } from './help/AskChannel';
import { DeskConversation, DeskHome } from './help/DeskChannel';
import { supportKind, type askKind } from './help/kinds';
import { supportSubject } from './help/subjects';

/** The places of the help in the open chat: what is asked, the requests to answer, a new one and a conversation. */
export function ChatHelpPlaces({ state, place, asking, version, drafts, go, refresh, onThread }: {
  state: ChatState;
  place: Place;
  asking: typeof askKind;
  /** Changes when the help has something new: the places of the help read it again. */
  version: string;
  drafts: MutableRefObject<Map<string, string>>['current'];
  go: (next: Place, instead?: boolean) => void;
  refresh: () => Promise<unknown>;
  onThread: (thread: HelpThread) => void;
}) {
  const kindOf = (channel: 'ask' | 'support') => (channel === 'ask' ? asking : supportKind);
  return <>
  {(place.at === 'ask' || place.at === 'support') && (
    <AskHome key={place.at} kind={kindOf(place.at)} onNew={subject => go({ at: 'new', channel: place.at, subject })}
      onOpen={id => go({ at: 'request', channel: place.at, id })} operation={state.operation} version={version} />
  )}
  {place.at === 'desk' && <DeskHome onOpen={id => go({ at: 'request', channel: 'desk', id })} version={version} />}
  {place.at === 'new' && (
    <NewRequest drafts={drafts} key={`${place.channel}:${place.subject}:${place.originId ?? ''}`} kind={kindOf(place.channel)} originId={place.originId}
      onSent={thread => { go({ at: 'request', channel: place.channel, id: thread.id }, true); void refresh(); }} start={place.start} subject={place.subject} />
  )}
  {place.at === 'request' && place.channel !== 'desk' && (
    <AskedConversation drafts={drafts} id={place.id} kind={kindOf(place.channel)} onChanged={() => void refresh()}
      onOrigin={(id, draft) => go({ at: 'request', channel: 'desk', id, draft })} onThread={onThread} />
  )}
  {place.at === 'request' && place.channel === 'desk' && (
    <DeskConversation draft={place.draft} drafts={drafts} id={place.id} key={`${place.id}:${place.draft ?? ''}`} onChanged={() => void refresh()} onThread={onThread}
      onAsk={state.operation || !hasSupport(state.help) ? undefined
        : thread => go({ at: 'new', channel: 'support', subject: supportSubject(thread.subject), originId: thread.id, start: `Pedido de ${thread.requester}: “${thread.messages[0]?.body ?? ''}”\n\n` })}
      onSupport={id => go({ at: 'request', channel: 'support', id })} />
  )}
  </>;
}
