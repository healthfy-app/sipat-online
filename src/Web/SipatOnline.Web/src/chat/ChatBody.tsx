import type { MutableRefObject } from 'react';
import type { ChatState, HelpThread } from '@/api';
import { ChatHelpPlaces } from './ChatHelpPlaces';
import { ChatNotice } from './ChatNotice';
import type { Heading, Place } from './chatPlace';
import { ChatPlaces } from './ChatPlaces';
import { Conversation } from './Conversation';
import type { askKind } from './help/kinds';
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
  <ChatHelpPlaces asking={asking} drafts={drafts} go={go} onThread={onThread} place={place} refresh={refresh} state={state} version={version} />
  </>;
}
