import type { MutableRefObject } from 'react';
import type { ChatState, HelpThread } from '@/api';
import { hasSupport } from './chatHelp';
import { ChatNotice } from './ChatNotice';
import type { Heading, Place } from './chatPlace';
import { ChatPlaces } from './ChatPlaces';
import { Conversation } from './Conversation';
import { AskedConversation, AskHome, NewRequest } from './help/AskChannel';
import { DeskConversation, DeskHome } from './help/DeskChannel';
import { supportKind, type askKind } from './help/kinds';
import { supportSubject } from './help/subjects';
import { Moderation } from './Moderation';

/** What the open chat shows under its header: the list, a group, the moderation or a place of the help. */
export function ChatBody({ state, place, asking, asked, support, version, drafts, go, refresh, onThread }: {
  state: ChatState;
  place: Place;
  asking: typeof askKind;
  /** Whose requests there are to answer. */
  asked: string;
  support: Heading;
  /** Changes when the help has something new: the places of the help read it again. */
  version: string;
  drafts: MutableRefObject<Map<string, string>>['current'];
  go: (next: Place, instead?: boolean) => void;
  refresh: () => Promise<unknown>;
  onThread: (thread: HelpThread) => void;
}) {
  return <>
  {place.at === 'list' && <ChatPlaces asking={asking} desk={asked} onPlace={go} state={state} support={support} />}
  {/* the notice is about the groups: asking for help does not wait for it */}
  {(place.at === 'group' || place.at === 'moderation') && !state.accepted && !state.operation && <ChatNotice onAccepted={refresh} />}
  {place.at === 'group' && (state.accepted || state.operation) && <Conversation group={place.group} key={place.group.id} state={state} />}
  {place.at === 'moderation' && (state.accepted || state.operation) && <Moderation audits={state.audits ?? true} onChanged={refresh} />}
  {(place.at === 'ask' || place.at === 'support') && (
    <AskHome key={place.at} kind={place.at === 'ask' ? asking : supportKind} onNew={subject => go({ at: 'new', channel: place.at, subject })}
      onOpen={id => go({ at: 'request', channel: place.at, id })} operation={state.operation} version={version} />
  )}
  {place.at === 'desk' && <DeskHome onOpen={id => go({ at: 'request', channel: 'desk', id })} version={version} />}
  {place.at === 'new' && (
    <NewRequest drafts={drafts} key={`${place.channel}:${place.subject}:${place.originId ?? ''}`} kind={place.channel === 'ask' ? asking : supportKind} originId={place.originId}
      onSent={thread => { go({ at: 'request', channel: place.channel, id: thread.id }, true); void refresh(); }} start={place.start} subject={place.subject} />
  )}
  {place.at === 'request' && place.channel !== 'desk' && (
    <AskedConversation drafts={drafts} id={place.id} kind={place.channel === 'ask' ? asking : supportKind} onChanged={() => void refresh()}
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
