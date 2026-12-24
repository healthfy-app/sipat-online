import { useCallback, useEffect, useImperativeHandle, useLayoutEffect, useRef, useState, type ReactNode, type Ref, type RefObject } from 'react';
import { attachPlayer, type AttachedPlayer } from '../core/attach';
import { readServerHold } from '../core/delivery';
import { automaticCeiling } from '../core/lighter';
import { addressOf, availableQualities, chooseSource, readConnection, readQualityPreference, saveQualityPreference, type QualityPreference, type VideoSource } from '../core/sources';
import type { Checkpoint } from '../core/checkpoints';
import type { PlayerEvent, PlayerEventHandler, SaveReason } from '../core/events';
import type { QualityLabel } from '../core/quality';
import type { PlayerRules } from '../core/rules';
import PlayerChrome from './PlayerChrome';
import QualityMenu from './QualityMenu';
import CaptionLine from './CaptionLine';
import CaptionsMenu, { readCaptionsPreference, saveCaptionsPreference, type CaptionsPreference, type PlayerCaption } from './CaptionsMenu';
import { texts } from './texts';
import { useDubbedAudio, type PlayerAudioTrack } from './useDubbedAudio';
import VolumeControl from './VolumeControl';
import SignLanguageBox from './SignLanguageBox';
import { Hand } from 'lucide-react';

export type { VideoSource, PlayerCaption, PlayerAudioTrack };

const audioKey = 'sipat-player-audio';
const signsKey = 'sipat-player-libras';
const noTracks: PlayerAudioTrack[] = [];

export interface SipatVideoPlayerHandle {
  requestSave(reason: SaveReason): Promise<boolean>;
  play(): Promise<void>;
  pause(): void;
}

export interface SipatVideoPlayerProps {
  /** Read once, at mount: to change the sources, remount the player (give it a new `key`). */
  sources: VideoSource[];
  title: string;
  /** Opt-in rules; leave out for free playback (previews). */
  rules?: PlayerRules;
  /** Seconds to start at. Read once, at mount: remount (new `key`) to change it. */
  resumeAt?: number;
  /** Furthest second already watched (the watch-in-order limit). Read once, at mount: remount (new `key`) to change it. */
  furthest?: number;
  checkpoints?: Checkpoint[];
  /** Subtitles the video has, one per language; on by default, with a button to turn them off or pick a language. */
  captions?: PlayerCaption[];
  /** The dubbed sound the video has, one file per language; the gear then chooses between them and the original. */
  audioTracks?: PlayerAudioTrack[];
  /** Where the signs of Libras of this video are (a WebVTT); the bar then has a button that opens the avatar's box. */
  signLanguage?: string | null;
  /** Default true: the video pauses at each checkpoint. */
  pauseAtCheckpoints?: boolean;
  /** Shown over the paused video from the checkpoint until the screen stops passing it; the video then plays on. */
  activity?: ReactNode;
  onEvent?: PlayerEventHandler;
  preload?: 'none' | 'metadata';
  videoRef?: RefObject<HTMLVideoElement | null>;
  ref?: Ref<SipatVideoPlayerHandle>;
}

const noCaptions: PlayerCaption[] = [];

const sameSet =(a: ReadonlySet<string>, b: ReadonlySet<string>) => a.size === b.size && [...a].every(id => b.has(id));

/**
 * SIPAT Online video player: the `<video>`, our controls and timeline, the optional watch-in-order
 * and fixed-speed rules, activity checkpoints, and the save/coverage events the page listens to.
 * The browser still decodes the video.
 */
export default function SipatVideoPlayer({
  sources, title, rules, resumeAt, furthest, checkpoints = [], captions = noCaptions, audioTracks = noTracks, signLanguage = null, pauseAtCheckpoints = true, activity, onEvent,
  preload = 'metadata', videoRef, ref,
}: SipatVideoPlayerProps) {
  const video = useRef<HTMLVideoElement | null>(null);
  const [captionChoice, setCaptionChoice] = useState<CaptionsPreference>(() => readCaptionsPreference(captions));
  // the browser keeps one text track per <track>: only the chosen language is read, and CaptionLine draws it ("hidden")
  useEffect(() => {
    const element = video.current;
    if (!element || captions.length === 0) return;
    const apply = () => {
      for (const track of Array.from(element.textTracks)) {
        track.mode = track.language === captionChoice ? 'hidden' : 'disabled';
      }
    };
    apply();
    element.textTracks.addEventListener('addtrack', apply);
    return () => element.textTracks.removeEventListener('addtrack', apply);
  }, [captions, captionChoice]);
  // the dubbed track chosen last time on this device, when this video has it; otherwise the original sound
  const [audioChoice, setAudioChoice] = useState<string | null>(() => {
    let saved: string | null = null;
    try { saved = window.localStorage.getItem(audioKey); } catch { /* private mode */ }
    return audioTracks.find(track => track.language === saved)?.language ?? null;
  });
  const dubbed = audioTracks.find(track => track.language === audioChoice) ?? null;
  const sound = useDubbedAudio(video, dubbed?.src ?? null, () => setAudioChoice(null));
  function chooseAudio(language: string | null) {
    const track = audioTracks.find(item => item.language === language);
    if (track) sound.prime(track.src);
    setAudioChoice(track ? track.language : null);
    try { window.localStorage.setItem(audioKey, track ? track.language : 'original'); } catch { /* private mode */ }
  }
  // Libras stays as the person left it on this device; nothing of the avatar is loaded until it is turned on
  const [signing, setSigning] = useState(() => {
    try { return window.localStorage.getItem(signsKey) === 'on'; } catch { return false; }
  });
  function chooseSigning(on: boolean) {
    setSigning(on);
    try { window.localStorage.setItem(signsKey, on ? 'on' : 'off'); } catch { /* private mode */ }
  }
  const attached = useRef<AttachedPlayer | null>(null);
  const [failed, setFailed] = useState(false);
  const [fired, setFired] = useState<ReadonlySet<string>>(new Set());
  // how many jumps ahead the watch-in-order rule refused: the frame says so over the video at each one
  const [blocked, setBlocked] = useState(0);
  const [preference, setPreference] = useState<QualityPreference>(() => readQualityPreference());
  // The rendition playing (label and meter). Chosen once from the saved choice and the connection; after that attachPlayer changes it and tells us.
  // Asked through our server from the start when this tab already found that its network does not reach the storage
  // (see core/delivery.ts); attachPlayer reads the way from the element and changes it by itself when it has to.
  const [startDelivery] = useState(() => (readServerHold() ? 'server' as const : 'storage' as const));
  const [initial] = useState<VideoSource>(() => chooseSource(sources, preference, readConnection(), startDelivery, automaticCeiling()));
  const [initialAddress] = useState(() => addressOf(initial, startDelivery));
  const [current, setCurrent] = useState<VideoSource>(initial);
  // True after the player stepped down by itself: picking Automática again then keeps that rendition instead of climbing back.
  const steppedDown = useRef(false);

  // Latest props for the long-lived listeners, so the player is not re-attached on every render.
  // One source is reported as 'single'.
  const quality: QualityLabel = sources.length === 1 ? 'single' : current.quality ?? 'single';
  const latest = useRef({ onEvent, checkpoints, resumeAt, furthest, quality, preference, sources });
  latest.current = { onEvent, checkpoints, resumeAt, furthest, quality, preference, sources };

  const watchInOrder = rules?.watchInOrder;
  const fixedSpeed = rules?.fixedSpeed;
  // Attached in the layout phase: the first 'playing' or 'timeupdate' can come right after the commit.
  useLayoutEffect(() => {
    const element = video.current;
    if (!element) return;
    const syncFired = () => {
      const next = attached.current?.firedCheckpoints();
      if (next) setFired(current => sameSet(current, next) ? current : new Set(next));
    };
    const player = attachPlayer(element, {
      rules: { watchInOrder, fixedSpeed },
      resumeAt: latest.current.resumeAt,
      furthest: latest.current.furthest,
      quality: latest.current.quality,
      sources: latest.current.sources,
      preference: () => latest.current.preference,
      checkpoints: () => latest.current.checkpoints,
      pauseAtCheckpoints,
      onEvent: (event: PlayerEvent) => {
        if (event.type === 'error') setFailed(true);
        if (event.type === 'seekBlocked') setBlocked(count => count + 1);
        if (event.type === 'checkpoint') syncFired();
        if (event.type === 'qualityChange') {
          steppedDown.current = event.automatic;
          const next = latest.current.sources.find(source => source.quality === event.quality);
          if (next) setCurrent(next);
        }
        return latest.current.onEvent?.(event);
      },
    });
    attached.current = player;
    const syncEvents = ['timeupdate', 'seeked', 'ended'];
    syncEvents.forEach(name => element.addEventListener(name, syncFired));
    return () => {
      syncEvents.forEach(name => element.removeEventListener(name, syncFired));
      player.detach();
      if (attached.current === player) attached.current = null;
    };
  }, [watchInOrder, fixedSpeed, pauseAtCheckpoints]);

  const hadActivity = useRef(false);
  useEffect(() => {
    const has = Boolean(activity);
    if (hadActivity.current && !has) attached.current?.resumeAfterActivity();
    hadActivity.current = has;
  }, [activity]);

  useImperativeHandle(ref, () => ({
    requestSave: reason => attached.current?.requestSave(reason) ?? Promise.resolve(true),
    play: () => video.current?.play() ?? Promise.resolve(),
    pause: () => video.current?.pause(),
  }), []);

  const setVideo = useCallback((node: HTMLVideoElement | null) => {
    video.current = node;
    if (videoRef) videoRef.current = node;
  }, [videoRef]);

  function chooseQuality(value: QualityPreference) {
    setPreference(value);
    saveQualityPreference(value);
    if (value === 'auto' && steppedDown.current) return;
    const target = chooseSource(sources, value, readConnection(), attached.current?.delivery() ?? 'storage', automaticCeiling());
    if (target.quality && target.quality !== current.quality) attached.current?.switchQuality(target.quality);
  }

  function chooseCaptions(value: CaptionsPreference) {
    setCaptionChoice(value);
    saveCaptionsPreference(value);
  }

  function retry() {
    setFailed(false);
    video.current?.load();
  }

  const markers = checkpoints.map(item => ({ id: item.id, seconds: item.seconds, title: item.title, done: item.done || fired.has(item.id) }));
  const overlay = <>
    {failed && <div className="sipat-player-error" role="alert">
      <p>{texts.loadFailed}</p>
      <button className="sipat-player-retry" onClick={retry} type="button">{texts.retry}</button>
    </div>}
    {activity ? <div className="sipat-player-activity">{activity}</div> : null}
  </>;
  const stage = <>
    {captionChoice !== 'off' && captions.length > 0 && <CaptionLine language={captionChoice} videoRef={video} />}
    {signLanguage && signing && <SignLanguageBox onClose={() => chooseSigning(false)} src={signLanguage} videoRef={video} />}
  </>;

  return <PlayerChrome
    blocked={blocked} locked={!!watchInOrder} markers={markers} title={title} onSeek={seconds => attached.current?.seekTo(seconds)}
    controls={<>
      {signLanguage && <button
        aria-label={texts.signLanguageBox} aria-pressed={signing} className={`sipat-player-button${signing ? ' is-on' : ''}`}
        onClick={() => chooseSigning(!signing)} title={texts.signLanguageBox} type="button">
        <Hand aria-hidden="true" />
      </button>}
      {captions.length > 0 && <CaptionsMenu captions={captions} current={captionChoice} onChoose={chooseCaptions} />}
      {(sources.length > 1 || audioTracks.length > 0) && <QualityMenu
        audio={audioTracks.length > 0 ? { tracks: audioTracks, current: dubbed?.language ?? null, onChoose: chooseAudio } : undefined}
        available={sources.length > 1 ? availableQualities(sources) : []} current={current.quality} onChoose={chooseQuality} preference={preference} />}
    </>}
    volume={audioTracks.length > 0 ? <VolumeControl muted={sound.muted} onMuted={sound.setMuted} onVolume={sound.setVolume} volume={sound.volume} /> : undefined}
    overlay={overlay} stage={stage} unlocked={() => attached.current?.unlocked() ?? 0} videoRef={video}>
    <video
      aria-label={title} className="sipat-player-video" data-no-translate="hints" disablePictureInPicture playsInline preload={preload} slot="media"
      ref={setVideo} src={initialAddress} /* fixed: attachPlayer swaps the file; a re-render with a new src would load it twice */>
      {captions.map(caption => <track
        default={caption.language === captionChoice} key={caption.language} kind="subtitles" label={caption.label}
        src={caption.src} srcLang={caption.language} />)}
      {texts.unsupported}
    </video>
  </PlayerChrome>;
}
