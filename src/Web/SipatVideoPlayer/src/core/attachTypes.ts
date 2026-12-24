import type { Checkpoint } from './checkpoints';
import type { Delivery } from './delivery';
import type { PlayerEventHandler, SaveReason } from './events';
import type { QualityLabel } from './quality';
import type { PlayerRules } from './rules';
import type { QualityPreference, SourceQuality, VideoSource } from './sources';

export interface AttachOptions {
  /** Opt-in rules. Leave out for free playback (previews); the lesson page passes both. */
  rules?: PlayerRules;
  resumeAt?: number;
  furthest?: number;
  checkpoints?: () => Checkpoint[];
  /** Default true. When false no checkpoint is reported (the markers are only drawn). */
  pauseAtCheckpoints?: boolean;
  /** Default true. */
  reopenOnRewind?: boolean;
  /** The quality being played, for the quality report. Default 'single' (one source). */
  quality?: QualityLabel;
  /**
   * The renditions the viewer can switch between; the one being played is `quality`. A source with a
   * `fallback` is watched: when its file does not come from the storage, the same file is asked through
   * our server, from the same point, with nothing for the viewer to do (see delivery.ts).
   */
  sources?: VideoSource[];
  /** With 'auto' repeated stalls, or one long wait, step down by themselves while there is a lighter version. */
  preference?: () => QualityPreference;
  onEvent: PlayerEventHandler;
}

export interface AttachedPlayer {
  /** Seconds the viewer may reach (the Scrubber's "unlocked" bar). */
  unlocked(): number;
  /** Applies the seek rule; a blocked jump goes to the unlocked point and reports `seekBlocked`. */
  seekTo(seconds: number): void;
  /** For 'hidden' and 'leave' the quality report goes out first, while the page is still there. */
  requestSave(reason: SaveReason): Promise<boolean>;
  /** After an error, asks the file again, going on from the point where it stopped; both ways may be tried once more. */
  retry(): void;
  /** Plays another rendition from the same position; the lock and what was watched stay. */
  switchQuality(quality: SourceQuality): void;
  /** Closes the open activity and plays on. */
  resumeAfterActivity(): void;
  /** Checkpoints already fired (the markers drawn as done). */
  firedCheckpoints(): ReadonlySet<string>;
  /** The way the file is coming now. */
  delivery(): Delivery;
  detach(): void;
}

/** Listens to the video; the player takes every such listener off when it goes. */
export type ListenToVideo = (name: keyof HTMLVideoElementEventMap, handler: () => void) => void;
