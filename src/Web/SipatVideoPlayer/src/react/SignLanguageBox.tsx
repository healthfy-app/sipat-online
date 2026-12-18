import { useEffect, useRef, useState, type RefObject } from 'react';
import { ArrowLeftRight, X } from 'lucide-react';
import {
  firstSecondsPerSign, fitSignSpeed, learnSecondsPerSign, parseSignCues, signCueAt, signsAhead, signSpeed, signWindow, signWork,
  type SignCue,
} from '../core/signs';
import { refineGloss } from '../core/gloss';
import { texts } from './texts';

/** Where an avatar is: its page (it runs in a frame and takes the signs to make as messages) and the signs it asks for. */
interface AvatarHome { origin: string; page: string; signs: string; own: boolean; keepsSigns: boolean }

/**
 * The government's own (VLibras): used while the site has no avatar of its own to serve. Its signs are asked at the
 * address where the files are: the one the dictionary names only redirects there, one trip more for every sign.
 */
const government: AvatarHome = {
  origin: 'https://vlibras.gov.br', page: 'https://vlibras.gov.br/app/unity/index.html',
  signs: 'https://dicionario2.vlibras.gov.br/static/BUNDLES/2018.3.1/WEBGL/BR/', own: false, keepsSigns: false,
};

/** Where the browser keeps the signs (Cache API); the avatar's service worker (SipatLibras/sinais-sw.js) reads it. */
const signShelf = 'libras-sinais-v1';

/**
 * The service worker that hands the avatar each sign from the browser. The dictionary sends its signs with nothing
 * that lets the browser keep them, so without it every sign is asked again (over a second each), even one fetched
 * ahead. It answers for the avatar's page only, and is waited for a moment so the avatar comes up already in its hands.
 */
async function keepSignsInBrowser(): Promise<void> {
  if (!('serviceWorker' in navigator)) return;
  const registration = await navigator.serviceWorker.register('/libras/avatar/sinais-sw.js', { scope: '/libras/avatar/' });
  const worker = registration.installing ?? registration.waiting;
  if (!worker || registration.active) return;
  await new Promise<void>(resolve => {
    worker.addEventListener('statechange', () => { if (worker.state === 'activated' || worker.state === 'redundant') resolve(); });
    window.setTimeout(resolve, 3000);
  });
}

/**
 * The same avatar served by the site itself (the Libras service, at /libras/): its files stay in the browser and each
 * sign comes from our server instead of the government's dictionary. The service says which avatar it has; a site
 * without it (a developer's machine, the service stopped) answers something else, and the government's is used.
 */
let home: Promise<AvatarHome> | null = null;
function findAvatar(): Promise<AvatarHome> {
  home ??= (async () => {
    const answer = await fetch('/libras/avatar/revision.txt', { credentials: 'omit' });
    if (!answer.ok || !/^[0-9a-f]{40}$/.test((await answer.text()).trim())) return government;
    await keepSignsInBrowser().catch(() => undefined);
    // The signs are another matter: the dictionary may refuse our server (it does, from some networks). One common
    // sign is asked for, never from an old answer; if it does not come, the avatar is still ours and it asks the
    // dictionary itself, as before.
    const ownSigns = `${window.location.origin}/libras/sinais/2018.3.1/WEBGL/`;
    const keepsSigns = await fetch(`${ownSigns}CASA`, { credentials: 'omit', cache: 'no-store' }).then(sign => sign.ok).catch(() => false);
    return { origin: window.location.origin, page: '/libras/avatar/index.html', signs: keepsSigns ? ownSigns : government.signs, own: true, keepsSigns };
  })().catch(() => government);
  return home;
}
/**
 * The names of every sign the dictionary has (it publishes the list: about 24 thousand names, asked once a visit).
 * With it, a word that has no sign gives way to the form that has one; without it, the sentences go as they came.
 */
let names: Promise<Set<string> | null> | null = null;
function signNames(): Promise<Set<string> | null> {
  names ??= fetch('https://dicionario2.vlibras.gov.br/bundles', { credentials: 'omit' })
    .then(response => response.ok ? response.json() : null)
    .then(list => Array.isArray(list) && list.length > 1000 ? new Set<string>(list) : null)
    .catch(() => null);
  return names;
}
/** How many signs are fetched at a time, ahead of the video. */
const fetchesAtOnce = 4;
/** How long the avatar may take to come up before the box offers to try again (ms). */
const patienceMs = 25_000;
/** How long one turn of the avatar may last before the next sentence goes anyway (ms). */
const stuckMs = 20_000;
/** How many sentences may wait for the avatar: the older ones give way, so it never falls far behind the video. */
const sentencesWaiting = 2;
/** How early a sentence is handed to the avatar (s): its first sign takes a moment to start. */
const leadSeconds = 0.25;
/** How often the video's time is looked at (ms): the video's own event comes only about four times a second. */
const tickMs = 100;

/** One sign into the browser: onto the shelf the avatar's worker reads when there is one, else the browser's cache. */
async function fetchSign(url: string, shelf: boolean): Promise<void> {
  if (!shelf || typeof caches === 'undefined') {
    await fetch(url, { credentials: 'omit' }).then(response => response.arrayBuffer());
    return;
  }
  const kept = await caches.open(signShelf);
  if (await kept.match(url)) return;
  const response = await fetch(url, { credentials: 'omit' });
  if (response.ok) await kept.put(url, response);
}

/**
 * The small square over the video where the avatar signs what is said. The signs of each sentence come ready from
 * our server; this only hands each one to the avatar at its time, and stops and goes with the video.
 */
export default function SignLanguageBox({ videoRef, src, onClose }: {
  videoRef: RefObject<HTMLVideoElement | null>;
  /** The WebVTT with the signs of each sentence. */
  src: string;
  onClose: () => void;
}) {
  const frame = useRef<HTMLIFrameElement>(null);
  const [cues, setCues] = useState<SignCue[] | null>(null);
  const [state, setState] = useState<'loading' | 'ready' | 'failed'>('loading');
  const [progress, setProgress] = useState(0);
  const [attempt, setAttempt] = useState(0);
  const [left, setLeft] = useState(false);
  const [avatar, setAvatar] = useState<AvatarHome | null>(null);

  useEffect(() => {
    let live = true;
    void findAvatar().then(found => { if (live) setAvatar(found); });
    return () => { live = false; };
  }, []);

  useEffect(() => {
    let live = true;
    fetch(src, { credentials: 'same-origin' })
      .then(response => response.ok ? response.text() : Promise.reject(new Error(String(response.status))))
      .then(async text => {
        const known = await signNames();
        if (!live) return;
        const has = known ? (name: string) => known.has(name) : undefined;
        setCues(parseSignCues(text).map(cue => {
          const signs = has ? refineGloss(cue.text, has) : cue.text;
          return { ...cue, text: signs, work: signWork(signs, has) };
        }));
      })
      .catch(() => { if (live) setState('failed'); });
    return () => { live = false; };
  }, [src, attempt]);

  // the avatar says it is up; until then the box shows how far the download is
  useEffect(() => {
    setState('loading');
    setProgress(0);
    const onMessage = (event: MessageEvent) => {
      if (event.source !== frame.current?.contentWindow || event.data?.type !== 'unity_event') return;
      if (event.data.event === 'update_progress') setProgress(Number(event.data.data) || 0);
      else setState('ready');
    };
    window.addEventListener('message', onMessage);
    const timer = window.setTimeout(() => setState(current => current === 'loading' ? 'failed' : current), patienceMs);
    return () => { window.removeEventListener('message', onMessage); window.clearTimeout(timer); };
  }, [attempt, avatar]);

  // The signs of the next seconds are fetched before the avatar needs them, a few at a time, so it never waits for one
  // in the middle of a sentence. With our own avatar they go onto the shelf its worker hands them from, wherever they
  // come from: our server, or the government's when the dictionary refuses our server (as it does in production).
  useEffect(() => {
    const video = videoRef.current;
    if (!avatar || !cues || !video) return;
    const asked = new Set<string>();
    const queue: string[] = [];
    let flying = 0;
    let live = true;
    const next = () => {
      while (live && flying < fetchesAtOnce && queue.length > 0) {
        flying++;
        void fetchSign(avatar.signs + encodeURIComponent(queue.shift()!), avatar.own).catch(() => undefined)
          .finally(() => { flying--; next(); });
      }
    };
    const ahead = () => {
      for (const name of signsAhead(cues, video.currentTime, asked)) { asked.add(name); queue.push(name); }
      next();
    };
    video.addEventListener('timeupdate', ahead);
    video.addEventListener('seeked', ahead);
    ahead();
    return () => { live = false; video.removeEventListener('timeupdate', ahead); video.removeEventListener('seeked', ahead); };
  }, [avatar, cues, videoRef]);

  useEffect(() => {
    const video = videoRef.current;
    if (state !== 'ready' || !cues || !video || !avatar) return;
    const send = (method: string, params?: unknown) =>
      frame.current?.contentWindow?.postMessage({ type: 'unity', object: 'PlayerManager', method, params }, avatar.origin);
    let last = -1;
    let busy = false;
    // the sentences being signed, since when, and how long the video stood still meanwhile (the avatar waits with it)
    let playing: number[] = [];
    let since = 0;
    let stoodFor = 0;
    let stoodSince = 0;
    let speed: number = signSpeed.first;
    // how long a sign takes the avatar at speed 1: guessed at first, then learned from each sentence it finishes
    let pace = firstSecondsPerSign;
    // the sentences that came while the avatar was still signing: they wait for it, never cut it
    let waiting: number[] = [];
    send('setBaseUrl', avatar.signs);
    send('setSubtitlesState', 0);
    send('setSlider', speed);

    const work = (indexes: number[]) => indexes.reduce((sum, index) => sum + (cues[index].work ?? signWork(cues[index].text)), 0);
    const signingFor = () => {
      const now = Date.now();
      return (now - since - stoodFor - (stoodSince ? now - stoodSince : 0)) / 1000;
    };
    // Each turn at the speed that fits it in the time the video gives it (until the next sentence starts, at the
    // video's own speed), from what the avatar has shown of its pace: never cut, and never far behind the speech.
    const play = (indexes: number[]) => {
      const seconds = signWindow(cues, indexes[indexes.length - 1], video.currentTime) / (video.playbackRate || 1);
      const fitted = fitSignSpeed(work(indexes), seconds, pace);
      if (fitted !== speed) { speed = fitted; send('setSlider', speed); }
      busy = true;
      playing = indexes;
      since = Date.now();
      stoodFor = 0;
      stoodSince = video.paused ? since : 0;
      send('playNow', indexes.map(index => cues[index].text).join(' '));
    };
    const free = (finished: boolean) => {
      if (finished && playing.length > 0) pace = learnSecondsPerSign(pace, work(playing), signingFor(), speed);
      busy = false;
      playing = [];
      if (waiting.length === 0) return;
      const next = waiting;
      waiting = [];
      play(next);
    };
    const onMessage = (event: MessageEvent) => {
      if (event.source !== frame.current?.contentWindow || event.data?.type !== 'unity_event') return;
      const data = event.data.data;
      if (event.data.event === 'on_playing_state_change' && Array.isArray(data)) {
        // a new sentence starts with the avatar saying it stopped the old one: that is not the end of the new one
        if (data[0] === 'True') busy = true;
        else if (busy && Date.now() - since > 500) free(true);
      }
      if (event.data.event === 'counter_gloss' && Array.isArray(data) && data[1] > 0 && data[0] >= data[1] && busy) free(true);
    };
    const tick = () => {
      if (video.paused) return;
      // an avatar that never said it finished (a sign that did not come) does not hold the next sentences forever
      if (busy && signingFor() * 1000 > stuckMs) free(false);
      const index = signCueAt(cues, video.currentTime + leadSeconds);
      if (index === -1 || index === last) return;
      last = index;
      if (busy) { waiting = [...waiting, index].slice(-sentencesWaiting); return; }
      play([index]);
    };
    const onPause = () => { send('setPauseState', 1); if (busy && !stoodSince) stoodSince = Date.now(); };
    const onPlay = () => {
      send('setPauseState', 0);
      if (stoodSince) { stoodFor += Date.now() - stoodSince; stoodSince = 0; }
      tick();
    };
    const onSeeking = () => { send('stopAll'); last = -1; busy = false; playing = []; waiting = []; };
    window.addEventListener('message', onMessage);
    const ticking = window.setInterval(tick, tickMs);
    video.addEventListener('pause', onPause);
    video.addEventListener('play', onPlay);
    video.addEventListener('seeking', onSeeking);
    tick();
    return () => {
      window.removeEventListener('message', onMessage);
      window.clearInterval(ticking);
      video.removeEventListener('pause', onPause);
      video.removeEventListener('play', onPlay);
      video.removeEventListener('seeking', onSeeking);
      send('stopAll');
    };
  }, [state, cues, videoRef, avatar]);

  return <div className={`sipat-player-libras${left ? ' is-left' : ''}`} role="region" aria-label={texts.signLanguageBox}>
    {state !== 'failed' && avatar && <iframe allow="autoplay" className="sipat-player-libras-avatar" key={attempt} ref={frame} src={avatar.page} tabIndex={-1} title={texts.signLanguageBox} />}
    {state === 'loading' && <span className="sipat-player-libras-status" role="status">{texts.signLanguageLoading} {Math.round(progress * 100)}%</span>}
    {state === 'failed' && <span className="sipat-player-libras-status" role="alert">
      {texts.signLanguageFailed}
      <button onClick={() => setAttempt(value => value + 1)} type="button">{texts.retry}</button>
    </span>}
    <span className="sipat-player-libras-tools">
      <button aria-label={texts.signLanguageSide} onClick={() => setLeft(value => !value)} title={texts.signLanguageSide} type="button"><ArrowLeftRight aria-hidden="true" /></button>
      <button aria-label={texts.signLanguageClose} onClick={onClose} title={texts.signLanguageClose} type="button"><X aria-hidden="true" /></button>
    </span>
  </div>;
}
