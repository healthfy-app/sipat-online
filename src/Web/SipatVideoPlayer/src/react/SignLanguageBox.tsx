import { useEffect, useRef, useState, type RefObject } from 'react';
import { ArrowLeftRight, Hourglass, X } from 'lucide-react';
import { parseSignCues, withoutFullStop, type SignCue } from '../core/signs';
import { refineGloss } from '../core/gloss';
import { findAvatar, findSigns, signNames, type AvatarHome } from './avatarHome';
import { texts } from './texts';
import { useSigning } from './useSigning';

/** How long the avatar may go without coming any closer before the box offers to try again (ms). */
const patienceMs = 25_000;
/** Where the choice of the video waiting for the avatar is kept: it waits, unless the participant said not to. */
const waitKey = 'sipat-player-libras-wait';
/** How many times, in a video, the box says why the video stopped: after that the participant knows. */
const waitNotes = 3;
/** A stop this long was long enough for its note to be read (ms): shorter ones do not count as said. */
const notedAfterMs = 1500;
/** How long after the avatar says it is up its picture is taken as drawn, when it cannot say so itself (ms). */
const drawnAnywayMs = 1500;
/** The same for our own avatar, which says when it drew: only so that a browser where it never says does not hide it. */
const drawnLateMs = 5000;

type Drawing = Pick<WebGLRenderingContext, 'clearColor'>;
/** How faint the engine's white sheet must be, in a corner of the avatar's picture, for the picture to count as clear (0-255). */
const clearBelow = 16;

/**
 * Whether this browser can draw the avatar at all (WebGL). It is asked before the avatar's page is loaded: that page,
 * finding none, says so in a dialog of the browser over the whole site, and then shows an empty square.
 */
function canDraw(): boolean {
  try {
    const canvas = document.createElement('canvas');
    const drawing = (canvas.getContext('webgl') ?? canvas.getContext('experimental-webgl')) as WebGLRenderingContext | null;
    drawing?.getExtension('WEBGL_lose_context')?.loseContext();
    return Boolean(drawing);
  } catch {
    return false;
  }
}

/** Whether the picture the engine has just finished is clear in a corner, where the avatar never is. */
function cornerIsClear(drawing: WebGLRenderingContext, pixel: Uint8Array): boolean {
  if (drawing.getParameter(drawing.FRAMEBUFFER_BINDING) !== null) return false;
  pixel[3] = 255;
  drawing.readPixels(1, drawing.drawingBufferHeight - 2, 1, 1, drawing.RGBA, drawing.UNSIGNED_BYTE, pixel);
  return pixel[3] < clearBelow;
}

/**
 * Calls `done` when our own avatar can be seen. Its engine comes up with a white sheet over its whole frame and keeps
 * it for about a second over the first pictures of the avatar, fading it at the end: shown before that, the square
 * flashes white over the video. So each picture is looked at as the engine finishes it, and the avatar is taken as
 * drawn once it has said it is up (`up`) and a corner of its picture is clear. The avatar's page is ours (same address
 * as the site), so its drawing can be heard from here; the government's page cannot, and `false` is returned.
 */
function whenDrawn(frame: HTMLIFrameElement, up: () => boolean, done: () => void): boolean {
  try {
    const page = frame.contentWindow as (Window & { WebGLRenderingContext?: { prototype: Drawing }; WebGL2RenderingContext?: { prototype: Drawing } }) | null;
    const kinds = [page?.WebGLRenderingContext, page?.WebGL2RenderingContext].filter(kind => kind !== undefined);
    if (kinds.length === 0) return false;
    const pixel = new Uint8Array(4);
    const undo: Array<() => void> = [];
    let looking = false;
    let told = false;
    for (const kind of kinds) {
      const clearColor = kind.prototype.clearColor;
      undo.push(() => { kind.prototype.clearColor = clearColor; });
      // the engine sets the ground's colour at the start of every picture: the look is left for when it has finished
      // this one, and before the browser takes it to the screen
      kind.prototype.clearColor = function (this: WebGLRenderingContext, red: number, green: number, blue: number, alpha: number) {
        clearColor.call(this, red, green, blue, alpha);
        if (told || looking || !up()) return;
        looking = true;
        queueMicrotask(() => {
          looking = false;
          if (told || !cornerIsClear(this, pixel)) return;
          told = true;
          undo.forEach(back => back());
          done();
        });
      };
    }
    return true;
  } catch {
    return false;
  }
}

/**
 * The small square over the video where the avatar signs what is said. The signs of each sentence come ready from
 * our server; this brings the avatar up and shows it, and useSigning hands it each sentence at its time.
 */
export default function SignLanguageBox({ videoRef, src, onClose }: {
  videoRef: RefObject<HTMLVideoElement | null>;
  /** The WebVTT with the signs of each sentence. */
  src: string;
  onClose: () => void;
}) {
  const frame = useRef<HTMLIFrameElement>(null);
  const [able] = useState(canDraw);
  const [cues, setCues] = useState<SignCue[] | null>(null);
  const [known, setKnown] = useState<ReadonlySet<string> | null>(null);
  const [state, setState] = useState<'loading' | 'ready' | 'failed'>('loading');
  const [progress, setProgress] = useState(0);
  // the avatar is up some moments before its picture is: the frame is shown only once the avatar is in it
  const [drawn, setDrawn] = useState(false);
  const heard = useRef(false);
  const up = useRef(false);
  const [attempt, setAttempt] = useState(0);
  const [left, setLeft] = useState(false);
  const [waits, setWaits] = useState(() => {
    try { return window.localStorage.getItem(waitKey) !== 'off'; } catch { return true; }
  });
  const chooseWaits = (on: boolean) => {
    setWaits(on);
    try { window.localStorage.setItem(waitKey, on ? 'on' : 'off'); } catch { /* private mode */ }
  };
  const [noted, setNoted] = useState(0);
  const waitingSince = useRef(0);
  const [avatar, setAvatar] = useState<AvatarHome | null>(null);
  const [signsAt, setSignsAt] = useState<string | null>(null);

  // the avatar starts to load as soon as it is known where it is; where its signs are is asked meanwhile
  useEffect(() => {
    if (!able) return;
    let live = true;
    void findAvatar().then(found => {
      if (!live) return;
      setAvatar(found);
      void findSigns(found).then(address => { if (live) setSignsAt(address); });
    });
    return () => { live = false; };
  }, [able]);

  useEffect(() => {
    if (!able) return;
    let live = true;
    fetch(src, { credentials: 'same-origin' })
      .then(response => response.ok ? response.text() : Promise.reject(new Error(String(response.status))))
      .then(async text => {
        const names = await signNames();
        if (!live) return;
        const sentences = parseSignCues(text)
          .map(cue => ({ ...cue, text: withoutFullStop(names ? refineGloss(cue.text, name => names.has(name)) : cue.text) }))
          .filter(cue => cue.text !== '');
        setKnown(names);
        setCues(sentences);
      })
      .catch(() => { if (live) setState('failed'); });
    return () => { live = false; };
  }, [able, src, attempt]);

  // the avatar says it is up; until then the box shows how far the download is
  useEffect(() => {
    setState('loading');
    setProgress(0);
    setDrawn(false);
    heard.current = false;
    up.current = false;
    // a slow download is not a failed one: the patience starts again each time the avatar comes closer
    let timer = 0;
    let far = 0;
    const patience = () => {
      window.clearTimeout(timer);
      timer = window.setTimeout(() => setState(current => current === 'loading' ? 'failed' : current), patienceMs);
    };
    const onMessage = (event: MessageEvent) => {
      if (event.source !== frame.current?.contentWindow || event.data?.type !== 'unity_event') return;
      if (event.data.event === 'update_progress') {
        const now = Number(event.data.data) || 0;
        setProgress(now);
        if (now > far) { far = now; patience(); }
      } else {
        up.current = event.data.event !== 'on_error';
        setState(up.current ? 'ready' : 'failed');
      }
    };
    window.addEventListener('message', onMessage);
    patience();
    return () => { window.removeEventListener('message', onMessage); window.clearTimeout(timer); };
  }, [attempt, avatar]);

  // our own avatar is watched until its picture is clear (whenDrawn); another one is given a moment after it came up
  useEffect(() => {
    if (state !== 'ready' || drawn) return;
    const timer = window.setTimeout(() => setDrawn(true), heard.current ? drawnLateMs : drawnAnywayMs);
    return () => window.clearTimeout(timer);
  }, [state, drawn]);

  const { waiting, canWait } = useSigning(frame, videoRef, { avatar, signsAt, cues, known, ready: state === 'ready', coming: able && state === 'loading', waits });
  // the box says why the video stopped only the first times: each stop long enough to read the note counts, as it
  // ends (not the wait for an avatar still coming, which has its own note)
  useEffect(() => {
    if (waiting) { waitingSince.current = drawn ? Date.now() : 0; return; }
    if (waitingSince.current && Date.now() - waitingSince.current >= notedAfterMs) setNoted(count => count + 1);
    waitingSince.current = 0;
  }, [waiting]);

  const percent = Math.round(progress * 100);
  if (!able) return <div className={`sipat-player-libras${left ? ' is-left' : ''}`} role="region" aria-label={texts.signLanguageBox}>
    <span className="sipat-player-libras-status" role="alert">{texts.signLanguageUnsupported}</span>
    <span className="sipat-player-libras-tools">
      <button aria-label={texts.signLanguageClose} onClick={onClose} title={texts.signLanguageClose} type="button"><X aria-hidden="true" /></button>
    </span>
  </div>;
  return <div className={`sipat-player-libras${left ? ' is-left' : ''}${drawn ? ' is-drawn' : ''}`} role="region" aria-label={texts.signLanguageBox}>
    {state !== 'failed' && avatar && <iframe
      allow="autoplay" className="sipat-player-libras-avatar" key={attempt}
      onLoad={event => { heard.current = whenDrawn(event.currentTarget, () => up.current, () => setDrawn(true)); }}
      ref={frame} src={avatar.page} tabIndex={-1} title={texts.signLanguageBox} />}
    {state !== 'failed' && !drawn && <span className="sipat-player-libras-status" role="status">
      {texts.signLanguageLoading}{state === 'loading' && percent > 0 && percent < 100 ? ` ${percent}%` : ''}
      {waiting && <button onClick={() => chooseWaits(false)} type="button">{texts.signLanguageNoWait}</button>}
    </span>}
    {state === 'ready' && drawn && waiting && noted < waitNotes && <span className="sipat-player-libras-status is-waiting" role="status">
      {texts.signLanguageWaiting}
      <button onClick={() => chooseWaits(false)} type="button">{texts.signLanguageNoWait}</button>
    </span>}
    {state === 'failed' && <span className="sipat-player-libras-status" role="alert">
      {texts.signLanguageFailed}
      <button onClick={() => setAttempt(value => value + 1)} type="button">{texts.retry}</button>
    </span>}
    <span className="sipat-player-libras-tools">
      {canWait && <button aria-label={texts.signLanguageWait} aria-pressed={waits} className={waits ? 'is-on' : undefined} onClick={() => chooseWaits(!waits)} title={texts.signLanguageWait} type="button"><Hourglass aria-hidden="true" /></button>}
      <button aria-label={texts.signLanguageSide} onClick={() => setLeft(value => !value)} title={texts.signLanguageSide} type="button"><ArrowLeftRight aria-hidden="true" /></button>
      <button aria-label={texts.signLanguageClose} onClick={onClose} title={texts.signLanguageClose} type="button"><X aria-hidden="true" /></button>
    </span>
  </div>;
}
