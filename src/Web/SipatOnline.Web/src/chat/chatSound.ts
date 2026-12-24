import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { ChatState } from '@/api';

const KEY = 'sipat.chat.sound';
// C, E and G together, one a breath after the other: the chord of the chat
const NOTES = [523.25, 659.25, 783.99];

function remembered(): boolean {
  try { return localStorage.getItem(KEY) !== 'off'; } catch { return true; }
}

let context: AudioContext | null = null;
/** A browser lets a page sound only after the person touches it: the first touch leaves the sound ready. */
function ready(): AudioContext | null {
  try {
    context ??= new AudioContext();
    if (context.state === 'suspended') void context.resume().catch(() => undefined);
  } catch { context = null; }
  return context;
}

function play(): void {
  // nothing waits for a touch to sound later: a late chord would announce nothing
  if (context?.state !== 'running') return;
  const audio = context;
  NOTES.forEach((frequency, index) => {
    const note = audio.createOscillator();
    const volume = audio.createGain();
    const start = audio.currentTime + 0.02 + index * 0.02;
    note.frequency.value = frequency;
    volume.gain.setValueAtTime(0.0001, start);
    volume.gain.exponentialRampToValueAtTime(0.13, start + 0.008);
    volume.gain.exponentialRampToValueAtTime(0.0001, start + 0.7);
    note.connect(volume).connect(audio.destination);
    note.start(start);
    note.stop(start + 0.72);
  });
}

const videoPlaying = (): boolean => [...document.querySelectorAll('video')].some(video => !video.paused && !video.ended);

/**
 * The sound of a group that had nothing to read and now has: one chord, however many messages came, and none again
 * until the person reads it. Never for the group on the screen, over a video that plays, or for what was already
 * unread when the page opened. With the platform in several tabs, only one of them sounds.
 */
export function useChatSound(state: ChatState | null, viewing: string | null) {
  const [on, setOn] = useState(remembered);
  const seen = useRef<Map<string, number> | null>(null);
  const leader = useRef(!('locks' in navigator));

  useEffect(() => {
    const wake = () => { ready(); };
    const other = (event: StorageEvent) => { if (event.key === KEY) setOn(event.newValue !== 'off'); };
    window.addEventListener('pointerdown', wake);
    window.addEventListener('keydown', wake);
    window.addEventListener('storage', other);
    return () => {
      window.removeEventListener('pointerdown', wake);
      window.removeEventListener('keydown', wake);
      window.removeEventListener('storage', other);
    };
  }, []);

  useEffect(() => {
    if (!('locks' in navigator)) return undefined;
    const stop = new AbortController();
    let release = () => undefined as void;
    const held = new Promise<void>(resolve => { release = resolve; });
    navigator.locks.request('sipat.chat.sound', { signal: stop.signal }, () => { leader.current = true; return held; }).catch(() => undefined);
    return () => { leader.current = false; stop.abort(); release(); };
  }, []);

  // only an answer of the server makes a sound, never the person moving between groups or turning the sound on
  const heard = useEffectEvent(() => {
    if (!state?.available) { seen.current = null; return; }
    const before = seen.current;
    const onScreen = (id: string) => id === viewing && !document.hidden;
    const woke = before !== null && state.groups.some(group => group.unread > 0 && before.get(group.id) === 0 && !onScreen(group.id));
    // the group on the screen is read as it arrives, even if this answer left the server before that
    seen.current = new Map(state.groups.map(group => [group.id, onScreen(group.id) ? 0 : group.unread]));
    if (woke && on && leader.current && (state.accepted || state.operation) && !videoPlaying()) play();
  });
  useEffect(() => { heard(); }, [state]);

  const toggle = useCallback(() => {
    const next = !on;
    setOn(next);
    try { localStorage.setItem(KEY, next ? 'on' : 'off'); } catch { /* it holds until the page closes */ }
    // turning it on lets the person hear what they chose
    if (next) { const audio = ready(); if (audio) void audio.resume().then(play, () => undefined); }
    return next;
  }, [on]);

  // whether this tab is the one that sounds: the chat of the others, hidden, does not need to ask the server
  const leads = useCallback(() => leader.current, []);

  return { on, toggle, leads };
}
