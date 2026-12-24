// The avatar goes with the video: it is handed each sentence, the video stops for it when asked to, and both
// stop, jump and go on together.

import { createSignHold } from './signHold';
import { createSignTurns } from './signTurns';
import { finishPoint, sentenceInOrder, signPace, signStartDelay, videoWaits, waitPoint, type SignCue } from './signs';

/** How often the video's time is looked at (ms): the video's own event comes only about four times a second. */
const tickMs = 100;
/**
 * How long the video waits for an avatar that is up and still cannot be handed a sentence (ms): what is said when,
 * or where the signs are, did not come. Both are small and come in a moment; a connection that never brings them
 * does not keep the video stopped.
 */
const lackingMs = 8000;

/** Starts it for one video; gives the way to end it, which lets the video go and stops the avatar. */
export function signAlong(video: HTMLVideoElement, player: {
  /** The avatar's page, where it is. */
  frame: () => Window | null | undefined;
  /** Where the avatar's page is served from, when it is known. */
  origin: string | null;
  signsAt: string | null;
  cues: SignCue[] | null;
  /** The avatar said it is up. */
  ready: boolean;
  /** Whether the video stops for the avatar, as of now. */
  waits: () => boolean;
  onWaiting: (waiting: boolean) => void;
  onRefused: () => void;
}): () => void {
  const { origin, signsAt, cues, ready } = player;
  // the avatar can be handed sentences; until then the video may only be made to wait for it
  const sentences = ready && origin && signsAt ? cues : null;
  const send = (method: string, params?: unknown) => {
    if (origin) player.frame()?.postMessage({ type: 'unity', object: 'PlayerManager', method, params }, origin);
  };
  const turns = createSignTurns();
  const stop = createSignHold(video, { onWaiting: player.onWaiting, onRefused: player.onRefused });
  let exact = 0;
  let lackingSince = 0;
  if (sentences) {
    send('setBaseUrl', signsAt);
    send('setSubtitlesState', 0);
    send('setSlider', signPace);
  }

  /** Stops the video where the avatar is behind, or else comes back at the moment of the next stop. */
  const holdWhereBehind = (said: SignCue[], { time, lead, speed }: { time: number; lead: number; speed: number }) => {
    const last = turns.last();
    const busy = turns.busy();
    const pending = sentenceInOrder(said, last, time, lead);
    const beginsIn = busy ? Math.max(0, signStartDelay() - turns.since() / 1000) * speed : 0;
    const behind = videoWaits(said, { time, duration: video.duration, lead, pending: pending ? pending.index : null, handed: last, busy, beginsIn, held: stop.held() });
    stop.hold(behind);
    // the next stop falls between two looks: it is taken at its moment, inside the sentence it closes
    if (behind) return;
    const at = Math.min(busy ? finishPoint(said, last, video.duration) : Infinity, pending ? waitPoint(said, pending.index, lead) : Infinity);
    const until = (at - time) / speed * 1000;
    if (until > 0 && until < tickMs) exact = window.setTimeout(tick, until);
  };

  const tick = () => {
    window.clearTimeout(exact);
    // a video the participant stopped is not one that did not go on
    if (video.paused || video.seeking) { stop.forgetRestart(); return; }
    // out of view the avatar stands still (the browser stops drawing it): nothing is handed to it there, and the
    // video goes on by itself
    if (document.hidden) { stop.hold(false); return; }
    const time = video.currentTime;
    const speed = stop.speed();
    const lead = signStartDelay() * speed;
    if (stop.slipped(time)) { stop.refuse(); return; }
    // the speed did not come back: the video is started again by hand, once
    if (stop.standsStill()) { stop.refuse(); video.pause(); void video.play()?.catch(() => undefined); return; }
    if (sentences) {
      const text = turns.hand(sentences, { time, lead, inOrder: player.waits() });
      if (text !== null) send('playNow', text);
    }
    if (!player.waits()) { stop.hold(false); return; }
    if (ready && !sentences) {
      lackingSince ||= Date.now();
      if (Date.now() - lackingSince > lackingMs) { stop.hold(false); return; }
    }
    // what is said when is not known yet: the video does not go on without it
    if (!cues) { stop.hold(true); return; }
    holdWhereBehind(cues, { time, lead, speed });
  };
  const onMessage = (event: MessageEvent) => {
    if (event.source !== player.frame() || event.data?.type !== 'unity_event' || !turns.busy()) return;
    const data: unknown = event.data.data;
    if (!Array.isArray(data) || !turns.finished(event.data.event, data)) return;
    turns.free();
    tick();
  };
  // the video stops at its end too: the avatar still finishes the last sentence then
  const onPause = () => { if (sentences && !video.ended) send('setPauseState', 1); };
  const onPlay = () => { if (sentences) send('setPauseState', 0); turns.moved(); tick(); };
  const onSeeking = () => { if (sentences) send('stopAll'); turns.forget(); stop.hold(false); stop.forgetRestart(); };
  // Out of view, the avatar stands still while the video goes on: back in view, it would go on with a sentence the
  // video left long ago. That one is dropped, and the avatar takes the sentence of now.
  const onShown = () => {
    if (document.hidden) { stop.hold(false); return; }
    turns.moved();
    if (sentences && turns.leftBehind(sentences, video.currentTime, video.playbackRate || 1)) send('stopAll');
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
    stop.hold(false);
    if (sentences) send('stopAll');
  };
}
