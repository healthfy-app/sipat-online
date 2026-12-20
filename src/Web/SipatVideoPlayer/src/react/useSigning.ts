import { useEffect, useRef, useState, type RefObject } from 'react';
import { finishPoint, nextSentence, sentenceInOrder, signPace, signsAhead, signStartDelay, videoWaits, waitPoint, type SignCue } from '../core/signs';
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
/** How far a video stopped for the avatar may still go before the stop is taken as not obeyed (s). */
const slipSeconds = 0.5;
/** How long after it is let go a video must be moving again (ms). */
const restartMs = 2000;
/**
 * How long the video waits for an avatar that is up and still cannot be handed a sentence (ms): what is said when,
 * or where the signs are, did not come. Both are small and come in a moment; a connection that never brings them
 * does not keep the video stopped.
 */
const lackingMs = 8000;

/**
 * Whether this browser stops a playing video for the avatar and lets it go again (its speed set to 0, and back). It
 * is found out on the first stop: where that does not hold, no video is stopped again in this tab, and the avatar
 * signs what it has time for.
 */
const refusedKey = 'sipat-player-libras-wait-refused';
function stopsObeyed(): boolean {
  try { return window.sessionStorage.getItem(refusedKey) === null; } catch { return true; }
}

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
  /** The avatar is on its way: not up yet, and not given up on. */
  coming: boolean;
  /** The video waits for the avatar to finish each sentence, so that every sentence is signed. */
  waits: boolean;
}

/**
 * Makes the avatar in `frame` sign the video. The signs of the next seconds are fetched before it needs them; each
 * sentence is handed to it a little before it is spoken, so its first sign comes with the first word; it signs at one
 * speed from beginning to end, finishes every sentence it begins, and stops and goes with the video.
 *
 * The avatar signs slower than people speak. With `waits`, the video stops at the end of each sentence until the
 * avatar has finished it (and at its start, until the avatar is up), as a speaker stops for an interpreter: every
 * sentence is signed. Without it the video never stops, and the sentences the avatar has no time for are left out.
 * Says whether the video is stopped for the avatar now (`waiting`) and whether this browser can do it (`canWait`).
 */
export function useSigning(
  frame: RefObject<HTMLIFrameElement | null>, videoRef: RefObject<HTMLVideoElement | null>,
  { avatar, signsAt, cues, known, ready, coming, waits }: Signing,
): { waiting: boolean; canWait: boolean } {
  const [waiting, setWaiting] = useState(false);
  const [canWait, setCanWait] = useState(stopsObeyed);
  // read at every look, so that turning it on or off does not start the avatar's sentence again
  const holds = useRef(false);
  holds.current = waits && canWait;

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
    if (!video || !(ready || coming)) return;
    // the avatar can be handed sentences; until then the video may only be made to wait for it
    const sentences = ready && avatar && signsAt ? cues : null;
    const send = (method: string, params?: unknown) => {
      if (avatar) frame.current?.contentWindow?.postMessage({ type: 'unity', object: 'PlayerManager', method, params }, avatar.origin);
    };
    // the last sentence handed, whether the avatar is still signing it, when it was handed and when the avatar last
    // finished one of its signs
    let last = -1;
    let busy = false;
    let handedAt = 0;
    let movedAt = 0;
    // the video stopped for the avatar: the speed it had, where it stopped, and when and where it was let go
    let held = false;
    let pace = 1;
    let heldFrom = 0;
    let freedAt = 0;
    let freedFrom = 0;
    let exact = 0;
    let lackingSince = 0;
    if (sentences) {
      send('setBaseUrl', signsAt);
      send('setSubtitlesState', 0);
      send('setSlider', signPace);
    }

    const hold = (on: boolean) => {
      if (on) {
        if (!held) { held = true; pace = video.playbackRate || 1; heldFrom = video.currentTime; freedAt = 0; setWaiting(true); }
        // again, when something else set the speed meanwhile (another quality of the video, the rule of fixed speed)
        if (video.playbackRate !== 0) {
          try { video.playbackRate = 0; } catch { /* a browser that refuses it is found out just below */ }
          if (video.playbackRate !== 0) refuse();
        }
      } else if (held) {
        held = false;
        if (video.playbackRate === 0) video.playbackRate = pace;
        freedAt = Date.now();
        freedFrom = video.currentTime;
        setWaiting(false);
      }
    };
    /** This browser does not stop the video as asked: it is not stopped again, here or in the next videos. */
    const refuse = () => {
      try { window.sessionStorage.setItem(refusedKey, '1'); } catch { /* private mode: it is found out again in the next video */ }
      holds.current = false;
      hold(false);
      setCanWait(false);
    };

    const tick = () => {
      window.clearTimeout(exact);
      // a video the participant stopped is not one that did not go on
      if (video.paused || video.seeking) { freedAt = 0; return; }
      // out of view the avatar stands still (the browser stops drawing it): nothing is handed to it there, and the
      // video goes on by itself
      if (document.hidden) { hold(false); return; }
      const time = video.currentTime;
      const speed = held ? pace : video.playbackRate || 1;
      const lead = signStartDelay() * speed;
      if (held && time - heldFrom > slipSeconds) { refuse(); return; }
      if (freedAt && Date.now() - freedAt > restartMs) {
        // let go and still standing: the speed did not come back. The video is started again by hand, once.
        const standing = time - freedFrom < 0.05 && video.readyState >= 3;
        freedAt = 0;
        if (standing) { refuse(); video.pause(); void video.play()?.catch(() => undefined); return; }
      }
      if (sentences) {
        // an avatar that never says it finished (a sign that did not come) does not hold the next sentences forever
        if (busy && Date.now() - movedAt >= stuckMs) busy = false;
        if (!busy) {
          const next = holds.current ? sentenceInOrder(sentences, last, time, lead) : nextSentence(sentences, last, time, lead);
          if (next && time >= next.handAt) {
            last = next.index;
            busy = true;
            handedAt = movedAt = Date.now();
            send('playNow', sentences[next.index].text);
          }
        }
      }
      if (!holds.current) { hold(false); return; }
      if (ready && !sentences) {
        lackingSince ||= Date.now();
        if (Date.now() - lackingSince > lackingMs) { hold(false); return; }
      }
      // what is said when is not known yet: the video does not go on without it
      if (!cues) { hold(true); return; }
      const pending = sentenceInOrder(cues, last, time, lead);
      const beginsIn = busy ? Math.max(0, signStartDelay() - (Date.now() - handedAt) / 1000) * speed : 0;
      const stop = videoWaits(cues, { time, duration: video.duration, lead, pending: pending ? pending.index : null, handed: last, busy, beginsIn, held });
      hold(stop);
      // the next stop falls between two looks: it is taken at its moment, inside the sentence it closes
      if (!stop) {
        const at = Math.min(busy ? finishPoint(cues, last, video.duration) : Infinity, pending ? waitPoint(cues, pending.index, lead) : Infinity);
        const until = (at - time) / speed * 1000;
        if (until > 0 && until < tickMs) exact = window.setTimeout(tick, until);
      }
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
    const onPause = () => { if (sentences && !video.ended) send('setPauseState', 1); };
    const onPlay = () => { if (sentences) send('setPauseState', 0); movedAt = Date.now(); tick(); };
    const onSeeking = () => { if (sentences) send('stopAll'); last = -1; busy = false; hold(false); freedAt = 0; };
    // Out of view, the avatar stands still while the video goes on: back in view, it would go on with a sentence the
    // video left long ago. That one is dropped, and the avatar takes the sentence of now.
    const onShown = () => {
      if (document.hidden) { hold(false); return; }
      movedAt = Date.now();
      if (sentences && busy && video.currentTime > sentences[last].end + staleSeconds * (video.playbackRate || 1)) { send('stopAll'); busy = false; }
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
      window.clearTimeout(exact);
      video.removeEventListener('pause', onPause);
      video.removeEventListener('play', onPlay);
      video.removeEventListener('seeking', onSeeking);
      hold(false);
      if (sentences) send('stopAll');
    };
  }, [ready, coming, avatar, signsAt, cues, videoRef, frame]);

  return { waiting, canWait };
}
