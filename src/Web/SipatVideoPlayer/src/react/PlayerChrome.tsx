/// <reference path="./mediaChrome.d.ts" />
import { useEffect, useRef, useState, type PointerEvent, type ReactNode, type RefObject } from 'react';
import { Gamepad2, Lock, Maximize, Minimize, RotateCcw } from 'lucide-react';
import { loadMediaChrome } from './loadMediaChrome';
import PlayerNotice from './PlayerNotice';
import Scrubber, { type ScrubberMarker } from './Scrubber';
import { texts } from './texts';
import { useScreenAwake } from './useScreenAwake';
import './SipatVideoPlayer.css';

/** Two taps this close together (ms) on the left half of the video go back ten seconds. */
const doubleTapMs = 320;
/** How long the "watch to unlock" notice stays over the video (ms). */
const noticeMs = 3600;

/**
 * The player frame: the big play button, a dock of dark glass with our timeline and the Media Chrome controls, and a
 * fullscreen that keeps them. Over the video it also says when a jump ahead was refused and when a double tap went
 * back ten seconds. Used by `SipatVideoPlayer`.
 */
export default function PlayerChrome({ videoRef, title, locked, unlocked, markers, onSeek, blocked = 0, overlay, stage, controls, volume, children }: {
  /** Our own mute and volume, in place of Media Chrome's: used when the sound may be a dubbed track. */
  volume?: ReactNode;
  videoRef: RefObject<HTMLVideoElement | null>;
  /** The video's name, shown at the top while it fills the screen (the page around it is not there to say it). */
  title?: string;
  locked: boolean;
  unlocked: () => number;
  markers: ScrubberMarker[];
  onSeek: (seconds: number) => void;
  /** How many jumps ahead were refused so far: each new one shows the notice again. */
  blocked?: number;
  /** Drawn over the video, inside the frame (error panel, activity). */
  overlay?: ReactNode;
  /**
   * What stands over the picture without being a control (the subtitles, the Libras avatar). It lives inside the frame
   * of the controls, so the mouse over it is still the mouse over the video, and it is kept above the bar while the
   * bar shows.
   */
  stage?: ReactNode;
  /** Extra buttons of the control bar, before the fullscreen one (the quality menu). */
  controls?: ReactNode;
  /** The `<video slot="media">`. */
  children: ReactNode;
}) {
  const frame = useRef<HTMLDivElement>(null);
  const dock = useRef<HTMLDivElement>(null);
  const [fullscreen, setFullscreen] = useState(false);
  const [filling, setFilling] = useState(false);
  const [noticed, setNoticed] = useState(0);
  const [rewound, setRewound] = useState(0);
  const lastTap = useRef<{ time: number; left: boolean } | null>(null);

  useEffect(() => { loadMediaChrome(); }, []);
  useScreenAwake(videoRef);
  // How much of the picture the controls take from its bottom edge, measured: the subtitles and the avatar stand above
  // that line. The bar is taller under a finger and shorter on a phone, and a guess of its height put them on the bar.
  useEffect(() => {
    const bar = dock.current;
    const root = frame.current;
    if (!bar || !root || typeof ResizeObserver === 'undefined') return;
    const measure = () => {
      const room = bar.offsetHeight + (Number.parseFloat(getComputedStyle(bar).marginBottom) || 0);
      if (room > 0) root.style.setProperty('--sipat-player-room', `${Math.ceil(room)}px`);
    };
    const watch = new ResizeObserver(measure);
    watch.observe(bar);
    watch.observe(root);
    measure();
    return () => watch.disconnect();
  }, []);
  useEffect(() => {
    const onChange = () => setFullscreen(document.fullscreenElement === frame.current);
    document.addEventListener('fullscreenchange', onChange);
    return () => document.removeEventListener('fullscreenchange', onChange);
  }, []);
  useEffect(() => {
    if (!filling) return;
    const previous = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    // ancestors with transforms or container queries would trap a fixed element inside the page column
    document.documentElement.classList.add('sipat-player-filling');
    const onKey = (event: globalThis.KeyboardEvent) => { if (event.key === 'Escape') setFilling(false); };
    document.addEventListener('keydown', onKey);
    return () => {
      document.body.style.overflow = previous; document.removeEventListener('keydown', onKey);
      document.documentElement.classList.remove('sipat-player-filling');
    };
  }, [filling]);

  // a refused jump: the notice shows for a moment, and again (from the start) at each new try
  useEffect(() => {
    if (!blocked) return;
    setNoticed(blocked);
    const timer = window.setTimeout(() => setNoticed(0), noticeMs);
    return () => window.clearTimeout(timer);
  }, [blocked]);
  useEffect(() => {
    if (!rewound) return;
    const timer = window.setTimeout(() => setRewound(0), 800);
    return () => window.clearTimeout(timer);
  }, [rewound]);

  function toggleFullscreen() {
    const element = frame.current;
    if (!element) return;
    if (document.fullscreenElement) { void document.exitFullscreen(); return; }
    if (filling) { setFilling(false); return; }
    if (document.fullscreenEnabled && element.requestFullscreen) element.requestFullscreen().catch(() => setFilling(true));
    else setFilling(true);
  }

  /** On a touch screen, two quick taps on the left half of the picture go back ten seconds. Never forward. */
  function onTap(event: PointerEvent<HTMLDivElement>) {
    if (event.pointerType === 'mouse') return;
    // only the picture itself: the controls, the notice and an open activity keep their own taps
    const tag = (event.target as HTMLElement).tagName;
    if (tag !== 'MEDIA-CONTROLLER' && tag !== 'VIDEO') return;
    const box = event.currentTarget.getBoundingClientRect();
    const left = event.clientX - box.left < box.width / 2;
    const previous = lastTap.current;
    lastTap.current = { time: event.timeStamp, left };
    if (!left || !previous?.left || event.timeStamp - previous.time > doubleTapMs) return;
    lastTap.current = null;
    const video = videoRef.current;
    if (!video) return;
    onSeek(Math.max(0, video.currentTime - 10));
    setRewound(value => value + 1);
  }

  const expanded = fullscreen || filling;
  return <div className={`sipat-player${filling ? ' is-filling' : ''}`} onPointerUp={onTap} ref={frame}>
    {/* the keys Media Chrome does not answer: right (no skipping ahead), F (the full screen is ours), C (the browser's own
        subtitles would come over ours), up and down (under a dub they raise the silenced video), Shift+? (its list of keys) */}
    <media-controller class="sipat-player-controller" hotkeys="noarrowright nof noc noarrowup noarrowdown noshift+/" lang="pt" nomutedpref="">
      {children}
      {title && <div className="sipat-player-top" data-no-translate slot="top-chrome">{title}</div>}
      <media-loading-indicator noautohide slot="centered-chrome" />
      <media-play-button class="sipat-player-bigplay" slot="centered-chrome" />
      <div className="sipat-player-stage">{stage}</div>
      <div className="sipat-player-dock" ref={dock}>
        <Scrubber blocked={noticed > 0} locked={locked} markers={markers} onSeek={onSeek} unlocked={unlocked} videoRef={videoRef} />
        <media-control-bar class="sipat-player-bar">
          <media-play-button />
          <media-seek-backward-button seekoffset="10" />
          {volume ?? <>
            <media-mute-button />
            <media-volume-range />
          </>}
          <media-time-display showduration />
          <span className="sipat-player-spacer" />
          {markers.length > 0 && <span className="sipat-player-activities">
            <Gamepad2 aria-hidden="true" />{markers.filter(marker => marker.done).length}/{markers.length}
            <span className="sipat-player-sr-only"> {texts.activitiesDone}</span>
          </span>}
          {controls}
          <button aria-label={expanded ? texts.exitFullscreen : texts.fullscreen} className="sipat-player-button" onClick={toggleFullscreen} type="button">
            {expanded ? <Minimize aria-hidden="true" /> : <Maximize aria-hidden="true" />}
          </button>
        </media-control-bar>
      </div>
    </media-controller>
    {noticed > 0 && <PlayerNotice icon={<Lock />} key={noticed} text={texts.seekBlocked} title={texts.watchToUnlock} />}
    {rewound > 0 && <span aria-hidden="true" className="sipat-player-rewind" key={rewound}><RotateCcw />10 s</span>}
    <span aria-live="polite" className="sipat-player-sr-only">{rewound > 0 ? texts.back10 : ''}</span>
    {overlay}
  </div>;
}
