// Measures the quality of one video playback session. Pure TypeScript: no React and no
// imports from the app; the player knows nothing about lessons or API sessions.

import type { Delivery, FallbackReason } from './delivery';
import { safeEnvironment } from './playbackEnvironment';
import { MAX_DURATION_MS, MAX_QUALITY_SWITCHES, MAX_STALL_COUNT, MAX_STARTUP_MS, clampInt } from './qualityLimits';
import type { FlushReason, PlaybackEnvironment, PlayerQualitySummary, QualityLabel, QualityTracker } from './qualityTypes';
import { safeUuid } from './uuid';

export { detectDevice, readPlaybackEnvironment } from './playbackEnvironment';
export type * from './qualityTypes';

const NEVER_STARTED_MS = 30_000;
const INTERVAL_MS = 60_000;
const PAUSED_MS = 30_000;
const MIN_STALL_MS = 500;

function errorKindOf(video: HTMLVideoElement): PlayerQualitySummary['errorKind'] {
  switch (video.error?.code) {
    case 2:
      return 'network';
    case 3:
      return 'decode';
    case 4:
      return 'source';
    default:
      return 'unknown';
  }
}

export function trackPlaybackQuality(
  video: HTMLVideoElement,
  options: {
    quality: QualityLabel;
    /** The way the first file is asked. Default 'storage'. */
    delivery?: Delivery;
    /** Why it starts through the server, when it does. */
    fallbackReason?: FallbackReason | null;
    environment?: PlaybackEnvironment;
    /** Called when a counted stall (500 ms or more) ends. */
    onStall?: (durationMs: number) => void;
    onReport: (summary: PlayerQualitySummary, reason: FlushReason) => void;
  },
): QualityTracker {
  const environment = options.environment ?? safeEnvironment();
  const id = safeUuid();

  let stopped = false;
  let startedAt: string | null = null;
  let playRequestedAt = 0;
  let startupMs: number | null = null;
  let hasPlayed = false; // first 'playing' seen
  let neverStarted = false;
  let stallCount = 0;
  let stallMs = 0;
  let watchedMs = 0;
  let playingSince: number | null = null;
  let waitingSince: number | null = null;
  let errorKind: PlayerQualitySummary['errorKind'] = null;
  let quality = options.quality;
  let qualitySwitches = 0;
  let switching = false; // a source change is loading: its waiting is not a stall
  let delivery: Delivery = options.delivery ?? 'storage';
  let fallbackReason: FallbackReason | null = options.fallbackReason ?? null;
  let startedByError = false; // the session was opened by an error, with no play asked yet

  let neverStartedTimer: ReturnType<typeof setTimeout> | null = null;
  let intervalTimer: ReturnType<typeof setInterval> | null = null;
  let pausedTimer: ReturnType<typeof setTimeout> | null = null;

  const now = () => performance.now();

  function clearNeverStarted() {
    if (neverStartedTimer !== null) clearTimeout(neverStartedTimer);
    neverStartedTimer = null;
  }
  function clearInterval_() {
    if (intervalTimer !== null) clearInterval(intervalTimer);
    intervalTimer = null;
  }
  function clearPaused() {
    if (pausedTimer !== null) clearTimeout(pausedTimer);
    pausedTimer = null;
  }

  function closeWatched() {
    if (playingSince !== null) {
      watchedMs += now() - playingSince;
      playingSince = null;
    }
  }

  function buildSummary(): PlayerQualitySummary {
    const t = now();
    const watched = watchedMs + (playingSince !== null ? t - playingSince : 0);
    // A stall still open at flush is reported without touching the accumulators,
    // so the real 'playing' that closes it later does not count it twice.
    const openStall = waitingSince !== null ? t - waitingSince : 0;
    const reportOpen = openStall >= MIN_STALL_MS;
    return {
      id,
      startedAt: startedAt ?? new Date().toISOString(),
      timezoneOffsetMinutes: environment.timezoneOffsetMinutes,
      startupMs: startupMs === null ? null : clampInt(startupMs, MAX_STARTUP_MS),
      neverStarted,
      stallCount: clampInt(stallCount + (reportOpen ? 1 : 0), MAX_STALL_COUNT),
      stallMs: clampInt(stallMs + (reportOpen ? openStall : 0), MAX_DURATION_MS),
      watchedMs: clampInt(watched, MAX_DURATION_MS),
      errorKind,
      quality,
      qualitySwitches: clampInt(qualitySwitches, MAX_QUALITY_SWITCHES),
      connectionType: environment.connectionType,
      downlinkMbps: environment.downlinkMbps,
      device: environment.device,
      delivery,
      fallbackReason,
    };
  }

  function flush(reason: FlushReason) {
    if (startedAt === null) return; // nothing before the first play
    try {
      options.onReport(buildSummary(), reason);
    } catch {
      // a failing report must never break playback
    }
  }

  function startInterval() {
    if (intervalTimer !== null) return;
    intervalTimer = setInterval(() => flush('interval'), INTERVAL_MS);
  }

  function armNeverStarted() {
    clearNeverStarted();
    neverStartedTimer = setTimeout(() => {
      neverStartedTimer = null;
      if (!hasPlayed) {
        neverStarted = true;
        flush('interval');
      }
    }, NEVER_STARTED_MS);
  }

  function onPlay() {
    clearPaused();
    if (startedAt !== null) return;
    startedAt = new Date().toISOString();
    playRequestedAt = now();
    armNeverStarted();
  }

  function onPlaying() {
    clearPaused();
    if (startedAt === null) return;
    if (!hasPlayed) {
      hasPlayed = true;
      startupMs = now() - playRequestedAt;
      neverStarted = false;
      clearNeverStarted();
    }
    switching = false;
    if (waitingSince !== null) {
      const duration = now() - waitingSince;
      waitingSince = null;
      if (duration >= MIN_STALL_MS) {
        stallCount += 1;
        stallMs += duration;
        try { options.onStall?.(duration); } catch { /* the page's reaction must not break the meter */ }
      }
    }
    if (playingSince === null) playingSince = now();
    startInterval();
  }

  /** A wait cut short by another file was the viewer's to wait through: it counts, up to this moment (the wait for the new file does not). */
  function countOpenWait() {
    const duration = waitingSince === null || switching ? 0 : now() - waitingSince;
    waitingSince = null;
    if (duration >= MIN_STALL_MS) { stallCount += 1; stallMs += duration; }
  }

  function onWaiting() {
    if (!hasPlayed) return;
    closeWatched();
    if (video.seeking || switching) return;
    if (waitingSince === null) waitingSince = now();
  }

  function onPause() {
    if (!hasPlayed || video.ended) return;
    closeWatched();
    waitingSince = null;
    clearInterval_();
    clearPaused();
    pausedTimer = setTimeout(() => {
      pausedTimer = null;
      if (video.paused) flush('paused');
    }, PAUSED_MS);
  }

  function onEnded() {
    if (!hasPlayed) return;
    closeWatched();
    waitingSince = null;
    clearInterval_();
    clearPaused();
    flush('ended');
  }

  function onError() {
    errorKind = errorKindOf(video);
    if (startedAt === null) { onPlay(); startedByError = true; } // an error before play starts the session
    if (!hasPlayed) {
      neverStarted = true;
      clearNeverStarted();
    }
    flush('interval');
  }

  const handlers: Array<[string, () => void]> = [
    ['play', () => { startedByError = false; onPlay(); }],
    ['playing', onPlaying],
    ['waiting', onWaiting],
    ['pause', onPause],
    ['emptied', () => { if (switching) waitingSince = null; }],
    ['ended', onEnded],
    ['error', onError],
  ];
  // Never let an exception escape an event handler.
  const guarded = handlers.map(([name, fn]) => {
    const wrapped = () => {
      try {
        fn();
      } catch {
        // ignore
      }
    };
    video.addEventListener(name, wrapped);
    return [name, wrapped] as const;
  });

  // The video may already be failed or playing when the tracker is created.
  try {
    if (video.error) onError();
    else if (!video.paused) onPlay();
  } catch {
    // ignore
  }

  return {
    flush(reason) {
      if (stopped) return;
      flush(reason);
    },
    setQuality(next) {
      if (stopped) return;
      quality = next;
      qualitySwitches += 1;
      closeWatched();
      countOpenWait();
      switching = true;
    },
    setDelivery(next, reason) {
      if (stopped) return;
      delivery = next;
      if (reason) fallbackReason = reason;
      closeWatched();
      countOpenWait();
      switching = true;
      errorKind = null;
      if (hasPlayed) return;
      neverStarted = false;
      if (startedByError) {
        // nobody asked to play yet: the session opens when they do
        startedByError = false;
        startedAt = null;
        clearNeverStarted();
      } else if (startedAt !== null) {
        armNeverStarted();
      }
    },
    stop() {
      if (stopped) return;
      flush('stop');
      stopped = true;
      for (const [name, wrapped] of guarded) video.removeEventListener(name, wrapped);
      clearNeverStarted();
      clearInterval_();
      clearPaused();
    },
  };
}
