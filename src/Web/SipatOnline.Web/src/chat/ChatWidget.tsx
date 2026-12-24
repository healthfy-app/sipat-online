import { useCallback, useEffect, useRef, useState } from 'react';
import type { HelpThread } from '@/api';
import { cn } from '@/lib/utils';
import { ChatBody } from './ChatBody';
import { ChatHeader } from './ChatHeader';
import { chatHeading } from './chatHeading';
import { helpNews } from './chatHelp';
import { ChatLauncher } from './ChatLauncher';
import type { Heading, Place } from './chatPlace';
import { askKind, supportKind } from './help/kinds';
import { subjectOf } from './help/subjects';
import { useChatAlerts } from './useChatAlerts';
import { useChatState } from './useChatState';

/**
 * The company's chat: a green round button at the bottom right of every page and, opened, the help and the groups the
 * person is in. The help is there in every company; the groups, where they are on. While it is closed it asks once a
 * minute whether something arrived; open in a group, every four seconds. Where there is neither, it shows nothing at all.
 */
export function ChatWidget({ aboveBottomBar = false }: { aboveBottomBar?: boolean }) {
  const { state, refresh } = useChatState();
  const [open, setOpen] = useState(false);
  const [path, setPath] = useState<Place[]>([]);
  const [heading, setHeading] = useState<Heading | null>(null);
  // what was being written in each place of the help: closing the chat does not lose it
  const drafts = useRef(new Map<string, string>()).current;

  // who has nothing here but the help starts on it
  const alone = state !== null && !state.available && !state.help.answers;
  const place: Place = path.at(-1) ?? (alone ? { at: 'ask' } : { at: 'list' });
  const inHelp = place.at === 'ask' || place.at === 'support' || place.at === 'desk' || place.at === 'new' || place.at === 'request';

  const reading = place.at === 'group' || place.at === 'request';
  const { soundOn, soundSaid, toggleSound } = useChatAlerts({
    state, open, reading, viewing: !open ? null : place.at === 'group' ? place.group.id : inHelp ? 'help' : null, refresh,
  });
  useEffect(() => {
    if (!open) return;
    const close = (event: KeyboardEvent) => { if (event.key === 'Escape') setOpen(false); };
    window.addEventListener('keydown', close);
    return () => window.removeEventListener('keydown', close);
  }, [open]);

  // the place that opens takes the keyboard, unless something in it already asked for it
  const panel = useRef<HTMLElement>(null);
  useEffect(() => { if (open && !panel.current?.contains(document.activeElement)) panel.current?.focus({ preventScroll: true }); }, [open, path]);

  const go = useCallback((next: Place, instead = false) => { setHeading(null); setPath(current => [...(instead ? current.slice(0, -1) : current), next]); }, []);
  const back = () => { setHeading(null); setPath(current => current.slice(0, -1)); void refresh(); };
  /** The conversation says who it is with once it knows. */
  const name = useCallback((thread: HelpThread) => {
    const place = [thread.unit, thread.sector].filter(Boolean).join(' · ');
    setHeading(thread.asking
      ? { title: subjectOf(thread.subject).name, subtitle: thread.origin ? `Sobre o pedido de ${thread.origin.requester}` : thread.toOperation ? supportKind.title : askKind.subtitle }
      : { title: <span data-no-translate="name">{thread.requester}</span>, subtitle: place ? <span data-no-translate>{place}</span> : subjectOf(thread.subject).name });
  }, []);

  if (!state || (!state.available && !state.help.asks && !state.help.answers)) return null;
  const unread = state.groups.reduce((total, item) => total + item.unread, 0) + (state.available && state.moderates ? state.reports : 0) + helpNews(state);
  const version = `${state.help.waiting}.${state.help.unread}.${state.help.open}`;
  const { asking, asked, support, said } = chatHeading(state, place, heading);

  return (
    <>
      {!open && <ChatLauncher aboveBottomBar={aboveBottomBar} alone={alone} groups={state.available} onOpen={() => setOpen(true)} unread={unread} />}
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
          <ChatHeader onBack={path.length > 0 ? back : null} onClose={() => setOpen(false)} onSound={toggleSound} said={said} soundOn={soundOn} soundSaid={soundSaid} />
          <ChatBody asked={asked} asking={asking} drafts={drafts} go={go} onThread={name} place={place} refresh={refresh} state={state} support={support} version={version} />
        </section>
      )}
    </>
  );
}
