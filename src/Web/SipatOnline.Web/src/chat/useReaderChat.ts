import { useEffect, useRef, useState } from 'react';
import { getChatState, readChatOfCompany, type ChatCompanySwitch, type ChatGroup, type ChatState } from '@/api';
import { showPicturesOf } from '@/partners/partnerMode';
import { useChatSound } from './chatSound';

/** The chat of the company chosen in the reader: what the server says of it, the group open and the sound. */
export function useReaderChat(companies: ChatCompanySwitch[]) {
  const [companyId, setCompanyId] = useState<string | null>(companies[0]?.id ?? null);
  const [state, setState] = useState<ChatState | null>(null);
  const [group, setGroup] = useState<ChatGroup | null>(null);
  const [moderating, setModerating] = useState(false);
  const sound = useChatSound(state, moderating || !group ? null : group.id);

  useEffect(() => {
    readChatOfCompany(companyId);
    showPicturesOf(companyId);
    setState(null);
    setGroup(null);
    if (!companyId) return undefined;
    let alive = true;
    const load = () => getChatState().then(next => {
      if (!alive) return;
      setState(next);
      setGroup(current => current ?? next.groups[0] ?? null);
    }, () => undefined);
    void load();
    const timer = window.setInterval(() => { if (!document.hidden || sound.on) void load(); }, 20_000);
    return () => { alive = false; window.clearInterval(timer); readChatOfCompany(null); showPicturesOf(null); };
  }, [companyId, sound.on]);

  const open = (entry: ChatGroup) => { setGroup(entry); setModerating(false); };
  // an answer of the company that was left does not paint the one now on screen
  const shown = useRef(companyId);
  shown.current = companyId;
  const refresh = () => {
    const asked = companyId;
    return getChatState().then(next => { if (shown.current === asked) setState(next); });
  };
  return { companyId, setCompanyId, state, group, open, moderating, moderate: () => setModerating(true), sound, refresh };
}
