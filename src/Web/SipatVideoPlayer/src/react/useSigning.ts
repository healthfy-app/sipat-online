import { useEffect, type RefObject } from 'react';
import { nextSentence, signPace, signsAhead, signStartDelay, type SignCue } from '../core/signs';
import { fetchSign, type AvatarHome } from './avatarHome';

/** How many signs are fetched at a time, ahead of the video. */
const fetchesAtOnce = 4;
/** How often the video's time is looked at (ms): the video's own event comes only about four times a second. */
const tickMs = 100;
/**
 * How long the avatar may go without finishing a sign before the next sentence goes anyway (ms). Its longest sign is
 * a name spelled letter by letter: eleven letters take it seven seconds, thirty take it this long.
 */
const stuckMs = 20_000;
/** A sentence cannot be finished this soon after it is handed (ms): the avatar takes over a second to begin. */
const settleMs = 500;
/** Back on a page that was out of view: a sentence the video left this far behind is dropped (s). */
const staleSeconds = 5;

/** What the avatar needs to sign a video: where it is, where its signs are, and the sentences. */
export interface Signing {
  avatar: AvatarHome | null;
  /** The address the signs are asked at. */
  signsAt: string | null;
  cues: SignCue[] | null;
  /** The names of the signs that exist, when the dictionary said them. */
  known: ReadonlySet<string> | null;
  /** The avatar said it is up. */
  ready: boolean;
}

/**
 * Makes the avatar in `frame` sign the video. The signs of the next seconds are fetched before it needs them; each
 * sentence is handed to it a little before it is spoken, so its first sign comes with the first word; it signs at one
 * speed from beginning to end, finishes every sentence it begins, and stops and goes with the video.
 */
export function useSigning(frame: RefObject<HTMLIFrameElement | null>, videoRef: RefObject<HTMLVideoElement | null>, { avatar, signsAt, cues, known, ready }: Signing): void {
  // The signs of the next seconds, a few at a time, so the avatar never waits for one in the middle of a sentence.
  // With our own avatar they go onto the shelf its worker hands them from, wherever they come from: our server, or
  // the government's when the dictionary refuses our server (as it does in production). A word the dictionary has no
  // sign for is spelled by the avatar: there is nothing to fetch for it.
  useEffect(() => {
    const video = videoRef.current;
    if (!avatar || !signsAt || !cues || !video) return;
    const asked = new Set<string>();
    const queue: string[] = [];
    let flying = 0;
    let live = true;
    const next = () => {
      while (live && flying < fetchesAtOnce && queue.length > 0) {
        flying++;
        void fetchSign(signsAt + encodeURIComponent(queue.shift()!), avatar.own).catch(() => undefined)
          .finally(() => { flying--; next(); });
      }
    };
    const ahead = () => {
      for (const name of signsAhead(cues, video.currentTime, asked)) {
        asked.add(name);
        if (!known || known.has(name)) queue.push(name);
      }
      next();
    };
    video.addEventListener('timeupdate', ahead);
    video.addEventListener('seeked', ahead);
    ahead();
    return () => { live = false; video.removeEventListener('timeupdate', ahead); video.removeEventListener('seeked', ahead); };
  }, [avatar, signsAt, cues, known, videoRef]);

  useEffect(() => {
    const video = videoRef.current;
    if (!ready || !avatar || !signsAt || !cues || !video) return;
    const send = (method: string, params?: unknown) =>
      frame.current?.contentWindow?.postMessage({ type: 'unity', object: 'PlayerManager', method, params }, avatar.origin);
    // the last sentence handed, whether the avatar is still signing it, when it was handed and when the avatar last
    // finished one of its signs
    let last = -1;
    let busy = false;
    let handedAt = 0;
    let movedAt = 0;
    send('setBaseUrl', signsAt);
    send('setSubtitlesState', 0);
    send('setSlider', signPace);

    const tick = () => {
      // out of view the avatar stands still (the browser stops drawing it): nothing is handed to it there
      if (video.paused || video.seeking || document.hidden) return;
      if (busy) {
        // an avatar that never says it finished (a sign that did not come) does not hold the next sentences forever
        if (Date.now() - movedAt < stuckMs) return;
        busy = false;
      }
      const next = nextSentence(cues, last, video.currentTime, signStartDelay() * (video.playbackRate || 1));
      if (!next || video.currentTime < next.handAt) return;
      last = next.index;
      busy = true;
      handedAt = movedAt = Date.now();
      send('playNow', cues[next.index].text);
    };
    const free = () => { busy = false; tick(); };
    const onMessage = (event: MessageEvent) => {
      if (event.source !== frame.current?.contentWindow || event.data?.type !== 'unity_event' || !busy) return;
      const data: unknown = event.data.data;
      if (!Array.isArray(data)) return;
      // a new sentence starts with the avatar saying it stopped the old one: that is not the end of the new one
      const settled = Date.now() - handedAt > settleMs;
      if (event.data.event === 'counter_gloss') {
        movedAt = Date.now();
        // how many signs it finished, and how many the sentence has
        if (settled && Number(data[1]) > 0 && Number(data[0]) >= Number(data[1])) free();
      } else if (event.data.event === 'on_playing_state_change' && settled && data[0] !== 'True') free();
    };
    // the video stops at its end too: the avatar still finishes the last sentence then
    const onPause = () => { if (!video.ended) send('setPauseState', 1); };
    const onPlay = () => { send('setPauseState', 0); movedAt = Date.now(); tick(); };
    const onSeeking = () => { send('stopAll'); last = -1; busy = false; };
    // Out of view, the avatar stands still while the video goes on: back in view, it would go on with a sentence the
    // video left long ago. That one is dropped, and the avatar takes the sentence of now.
    const onShown = () => {
      if (document.hidden) return;
      movedAt = Date.now();
      if (busy && video.currentTime > cues[last].end + staleSeconds * (video.playbackRate || 1)) { send('stopAll'); busy = false; }
      tick();
    };
    window.addEventListener('message', onMessage);
    document.addEventListener('visibilitychange', onShown);
    const ticking = window.setInterval(tick, tickMs);
    video.addEventListener('pause', onPause);
    video.addEventListener('play', onPlay);
    video.addEventListener('seeking', onSeeking);
    tick();
    return () => {
      window.removeEventListener('message', onMessage);
      document.removeEventListener('visibilitychange', onShown);
      window.clearInterval(ticking);
      video.removeEventListener('pause', onPause);
      video.removeEventListener('play', onPlay);
      video.removeEventListener('seeking', onSeeking);
      send('stopAll');
    };
  }, [ready, avatar, signsAt, cues, videoRef, frame]);
}
