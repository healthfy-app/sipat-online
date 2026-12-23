// What the quality meter of a playback says. Pure TypeScript.

import type { Delivery, FallbackReason } from './delivery';

export type QualityLabel = 'single' | '1080p' | '720p' | '480p';
export type PlaybackDevice = 'phone' | 'tablet' | 'desktop';

export interface PlaybackEnvironment {
  connectionType: 'slow-2g' | '2g' | '3g' | '4g' | null;
  downlinkMbps: number | null;
  device: PlaybackDevice;
  timezoneOffsetMinutes: number;
}

/** One playback session's quality, as the player measures it. The app adds the lesson and its API session. */
export interface PlayerQualitySummary {
  id: string;
  startedAt: string;
  timezoneOffsetMinutes: number;
  startupMs: number | null;
  neverStarted: boolean;
  stallCount: number;
  stallMs: number;
  watchedMs: number;
  errorKind: 'network' | 'decode' | 'source' | 'unknown' | null;
  quality: QualityLabel;
  qualitySwitches: number;
  connectionType: PlaybackEnvironment['connectionType'];
  downlinkMbps: number | null;
  device: PlaybackDevice;
  /** The way the file is coming now: straight from the storage, or through our server. */
  delivery: Delivery;
  /** Why this playback went through the server; null when it never did. */
  fallbackReason: FallbackReason | null;
}

export type FlushReason = 'interval' | 'paused' | 'ended' | 'hidden' | 'leave' | 'stop';

export interface QualityTracker {
  flush(reason: FlushReason): void;
  stop(): void;
  /** The source changed: counts a switch and ignores the waiting it causes until the next 'playing'. */
  setQuality(quality: QualityLabel): void;
  /**
   * The same file is asked again by the other way. What failed was the way, not the playback: the error it gave
   * is forgotten, and the wait for the new file is not a stall. `reason` is kept as why the server was needed.
   */
  setDelivery(delivery: Delivery, reason: FallbackReason | null): void;
}
