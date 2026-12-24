import { useCallback, useRef, useState } from 'react';
import type { ChatState } from '@/api';
import { cn } from '@/lib/utils';
import { ChatBody } from './ChatBody';
import { ChatHeader } from './ChatHeader';
import { chatHeading } from './chatHeading';
import { helpNews } from './chatHelp';
import { ChatLauncher } from './ChatLauncher';
import type { Place } from './chatPlace';
import { useChatAlerts } from './useChatAlerts';
import { useChatPanel } from './useChatPanel';
import { useChatPath } from './useChatPath';
import { useChatState } from './useChatState';

const unreadOf = (state: ChatState) => state.groups.reduce((total, item) => total + item.unread, 0) + (state.available && state.moderates ? state.reports : 0) + helpNews(state);

/** What is being looked at, for what arrives there to make no noise: a group, the help, or nothing while the chat is closed. */
function viewingOf(open: boolean, place: Place) {
  if (!open) return null;
  if (place.at === 'group') return place.group.id;
  const inHelp = place.at === 'ask' || place.at === 'support' || place.at === 'desk' || place.at === 'new' || place.at === 'request';
  return inHelp ? 'help' : null;
}

/**
 * The company's chat: a green round button at the bottom right of every page and, opened, the help and the groups the
 * person is in. The help is there in every company; the groups, where they are on. While it is closed it asks once a
 * minute whether something arrived; open in a group, every four seconds. Where there is neither, it shows nothing at all.
 */
export function ChatWidget({ aboveBottomBar = false }: { aboveBottomBar?: boolean }) {
  const { state, refresh } = useChatState();
  const [open, setOpen] = useState(false);
  const { path, place, alone, heading, go, back, name } = useChatPath(state, refresh);
  // what was being written in each place of the help: closing the chat does not lose it
  const drafts = useRef(new Map<string, string>()).current;

  const reading = place.at === 'group' || place.at === 'request';
  const { soundOn, soundSaid, toggleSound } = useChatAlerts({ state, open, reading, viewing: viewingOf(open, place), refresh });
  const close = useCallback(() => setOpen(false), []);
  const panel = useChatPanel(open, close, path);

  if (!state || (!state.available && !state.help.asks && !state.help.answers)) return null;
  const version = `${state.help.waiting}.${state.help.unread}.${state.help.open}`;
  const { asking, asked, support, said } = chatHeading(state, place, heading);

  return (
    <>
      {!open && <ChatLauncher aboveBottomBar={aboveBottomBar} alone={alone} groups={state.available} onOpen={() => setOpen(true)} unread={unreadOf(state)} />}
      {open && (
        <section
          aria-label="Chat da empresa"
          className={cn(
            'fixed right-4 bottom-4 z-50 flex h-[min(38rem,calc(100dvh-2rem))] w-[24rem] flex-col overflow-hidden rounded-2xl bg-card font-sans text-foreground shadow-overlay',
            'motion-safe:animate-rise-in max-[520px]:inset-0 max-[520px]:h-dvh max-[520px]:w-auto max-[520px]:rounded-none outline-none print:hidden',
          )}
          ref={panel}
          role="dialog"
          tabIndex={-1}
        >
          <ChatHeader onBack={path.length > 0 ? back : null} onClose={close} onSound={toggleSound} said={said} soundOn={soundOn} soundSaid={soundSaid} />
          <ChatBody asked={asked} asking={asking} drafts={drafts} go={go} onThread={name} place={place} refresh={refresh} state={state} support={support} version={version} />
        </section>
      )}
    </>
  );
}
