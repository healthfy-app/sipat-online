import { useEffect, useRef, useState, type RefObject } from 'react';
import { ArrowLeftRight, X } from 'lucide-react';
import { nextSignSpeed, parseSignCues, signCueAt, signSpeed, type SignCue } from '../core/signs';
import { texts } from './texts';

/** The government's avatar (VLibras): its page runs in a frame and takes the signs to make as messages. */
const avatarOrigin = 'https://vlibras.gov.br';
const avatarPage = `${avatarOrigin}/app/unity/index.html`;
const dictionary = 'https://dicionario2.vlibras.gov.br/2018.3.1/WEBGL/';
/** How long the avatar may take to come up before the box offers to try again (ms). */
const patienceMs = 25_000;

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

  useEffect(() => {
    let live = true;
    fetch(src, { credentials: 'same-origin' })
      .then(response => response.ok ? response.text() : Promise.reject(new Error(String(response.status))))
      .then(text => { if (live) setCues(parseSignCues(text)); })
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
  }, [attempt]);

  useEffect(() => {
    const video = videoRef.current;
    if (state !== 'ready' || !cues || !video) return;
    const send = (method: string, params?: unknown) =>
      frame.current?.contentWindow?.postMessage({ type: 'unity', object: 'PlayerManager', method, params }, avatarOrigin);
    let last = -1;
    let busy = false;
    let calm = 0;
    let speed: number = signSpeed.first;
    send('setBaseUrl', dictionary);
    send('setSubtitlesState', 0);
    send('setSlider', speed);

    const onMessage = (event: MessageEvent) => {
      if (event.source !== frame.current?.contentWindow || event.data?.type !== 'unity_event') return;
      const data = event.data.data;
      if (event.data.event === 'on_playing_state_change' && Array.isArray(data)) busy = data[0] === 'True';
      if (event.data.event === 'counter_gloss' && Array.isArray(data) && data[1] > 0 && data[0] >= data[1]) busy = false;
    };
    const tick = () => {
      if (video.paused) return;
      const index = signCueAt(cues, video.currentTime);
      if (index === -1 || index === last) return;
      calm = busy ? 0 : calm + 1;
      const faster = nextSignSpeed(speed, busy, calm);
      if (faster !== speed) { speed = faster; calm = 0; send('setSlider', speed); }
      last = index;
      busy = true;
      send('playNow', cues[index].text);
    };
    const onPause = () => send('setPauseState', 1);
    const onPlay = () => send('setPauseState', 0);
    const onSeeking = () => { send('stopAll'); last = -1; busy = false; };
    window.addEventListener('message', onMessage);
    video.addEventListener('timeupdate', tick);
    video.addEventListener('pause', onPause);
    video.addEventListener('play', onPlay);
    video.addEventListener('seeking', onSeeking);
    tick();
    return () => {
      window.removeEventListener('message', onMessage);
      video.removeEventListener('timeupdate', tick);
      video.removeEventListener('pause', onPause);
      video.removeEventListener('play', onPlay);
      video.removeEventListener('seeking', onSeeking);
      send('stopAll');
    };
  }, [state, cues, videoRef]);

  return <div className={`sipat-player-libras${left ? ' is-left' : ''}`} role="region" aria-label={texts.signLanguageBox}>
    {state !== 'failed' && <iframe allow="autoplay" className="sipat-player-libras-avatar" key={attempt} ref={frame} src={avatarPage} tabIndex={-1} title={texts.signLanguageBox} />}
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
