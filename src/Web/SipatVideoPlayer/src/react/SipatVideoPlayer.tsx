import { useCallback, useRef, type ReactNode, type Ref, type RefObject } from 'react';
import type { VideoSource } from '../core/sources';
import type { Checkpoint } from '../core/checkpoints';
import type { PlayerEventHandler } from '../core/events';
import type { QualityLabel } from '../core/quality';
import type { PlayerRules } from '../core/rules';
import PlayerChrome from './PlayerChrome';
import CaptionLine from './CaptionLine';
import type { PlayerCaption } from './CaptionsMenu';
import DubLostNotice from './DubLostNotice';
import PlayerControls from './PlayerControls';
import { texts } from './texts';
import { useAttachedPlayer, type SipatVideoPlayerHandle } from './useAttachedPlayer';
import { useCaptions } from './useCaptions';
import type { PlayerAudioTrack } from './useDubbedAudio';
import { useDubbing } from './useDubbing';
import { useQualityChoice } from './useQualityChoice';
import { useSignsSwitch } from './useSignsSwitch';
import VolumeControl from './VolumeControl';
import SignLanguageBox from './SignLanguageBox';

export type { VideoSource, PlayerCaption, PlayerAudioTrack, SipatVideoPlayerHandle };

const noTracks: PlayerAudioTrack[] = [];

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
  const { captionChoice, chooseCaptions } = useCaptions(video, captions);
  const { dubbed, sound, chooseAudio, dubLost } = useDubbing(video, audioTracks);
  const { signing, chooseSigning } = useSignsSwitch();
  const picked = useQualityChoice(sources);
  // One source is reported as 'single'.
  const quality: QualityLabel = sources.length === 1 ? 'single' : picked.current.quality ?? 'single';
  const player = useAttachedPlayer(video, {
    rules, pauseAtCheckpoints, activity, handle: ref,
    latest: { onEvent, checkpoints, resumeAt, furthest, quality, preference: picked.preference, sources },
    onQualityChange: picked.follow,
  });
  const { attached, failed, fired } = player;

  const setVideo = useCallback((node: HTMLVideoElement | null) => {
    video.current = node;
    if (videoRef) videoRef.current = node;
  }, [videoRef]);

  const markers = checkpoints.map(item => ({ id: item.id, seconds: item.seconds, title: item.title, done: item.done || fired.has(item.id) }));
  const overlay = <>
    {failed && <div className="sipat-player-error" role="alert">
      <p>{texts.loadFailed}</p>
      <button className="sipat-player-retry" onClick={player.retry} type="button">{texts.retry}</button>
    </div>}
    {dubLost && <DubLostNotice />}
    {activity ? <div className="sipat-player-activity">{activity}</div> : null}
  </>;
  const stage = <>
    {captionChoice !== 'off' && captions.length > 0 && <CaptionLine language={captionChoice} videoRef={video} />}
    {signLanguage && signing && <SignLanguageBox onClose={() => chooseSigning(false)} src={signLanguage} videoRef={video} />}
  </>;

  return <PlayerChrome
    blocked={player.blocked} locked={!!rules?.watchInOrder} markers={markers} title={title} onSeek={seconds => attached.current?.seekTo(seconds)}
    controls={<PlayerControls
      audio={{ tracks: audioTracks, current: dubbed?.language ?? null, onChoose: chooseAudio }}
      captions={{ list: captions, current: captionChoice, choose: chooseCaptions }}
      quality={{ sources, current: picked.current, preference: picked.preference, choose: value => picked.choose(value, attached.current) }}
      signs={{ offered: !!signLanguage, on: signing, choose: chooseSigning }} />}
    volume={audioTracks.length > 0 ? <VolumeControl muted={sound.muted} onMuted={sound.setMuted} onVolume={sound.setVolume} volume={sound.volume} /> : undefined}
    overlay={overlay} stage={stage} unlocked={() => attached.current?.unlocked() ?? 0} videoRef={video}>
    <video
      aria-label={title} className="sipat-player-video" data-no-translate="hints" disablePictureInPicture playsInline preload={preload} slot="media"
      ref={setVideo} src={picked.initialAddress} /* fixed: attachPlayer swaps the file; a re-render with a new src would load it twice */>
      {captions.map(caption => <track
        default={caption.language === captionChoice} key={caption.language} kind="subtitles" label={caption.label}
        src={caption.src} srcLang={caption.language} />)}
      {texts.unsupported}
    </video>
  </PlayerChrome>;
}
