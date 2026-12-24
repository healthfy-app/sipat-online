// Measures the quality of one video playback session. Pure TypeScript: no React and no
// imports from the app; the player knows nothing about lessons or API sessions.

import type { Delivery, FallbackReason } from './delivery';
import { createPlaybackTimes } from './playbackTimes';
import { errorKindOf, newSession, summaryOf } from './qualitySummary';
import { createQualityTimers } from './qualityTimers';
import type { FlushReason, PlaybackEnvironment, PlayerQualitySummary, QualityLabel, QualityTracker } from './qualityTypes';

export { detectDevice, readPlaybackEnvironment } from './playbackEnvironment';
export type * from './qualityTypes';

/** Listens without ever letting an exception escape an event handler. Gives the way to stop listening. */
function listenSafely(video: HTMLVideoElement, handlers: Array<[string, () => void]>): () => void {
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
  return () => { for (const [name, wrapped] of guarded) video.removeEventListener(name, wrapped); };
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
  const session = newSession(options);
  const times = createPlaybackTimes();
  const timers = createQualityTimers();

  let stopped = false;
  let playRequestedAt = 0;
  let hasPlayed = false; // first 'playing' seen
  let switching = false; // a source change is loading: its waiting is not a stall
  let startedByError = false; // the session was opened by an error, with no play asked yet

  function flush(reason: FlushReason) {
    if (session.startedAt === null) return; // nothing before the first play
    try {
      options.onReport(summaryOf(session, times), reason);
    } catch {
      // a failing report must never break playback
    }
  }

  function armNeverStarted() {
    timers.armNeverStarted(() => {
      if (!hasPlayed) {
        session.neverStarted = true;
        flush('interval');
      }
    });
  }

  function onPlay() {
    timers.clearPaused();
    if (session.startedAt !== null) return;
    session.startedAt = new Date().toISOString();
    playRequestedAt = performance.now();
    armNeverStarted();
  }

  function onPlaying() {
    timers.clearPaused();
    if (session.startedAt === null) return;
    if (!hasPlayed) {
      hasPlayed = true;
      session.startupMs = performance.now() - playRequestedAt;
      session.neverStarted = false;
      timers.clearNeverStarted();
    }
    switching = false;
    const stalledFor = times.endWait();
    if (stalledFor !== null) {
      try { options.onStall?.(stalledFor); } catch { /* the page's reaction must not break the meter */ }
    }
    times.startWatching();
    timers.startReports(() => flush('interval'));
  }

  function onWaiting() {
    if (!hasPlayed) return;
    times.closeWatched();
    if (video.seeking || switching) return;
    times.startWait();
  }

  function onPause() {
    if (!hasPlayed || video.ended) return;
    times.closeWatched();
    times.dropWait();
    timers.clearReports();
    timers.armPaused(() => { if (video.paused) flush('paused'); });
  }

  function onEnded() {
    if (!hasPlayed) return;
    times.closeWatched();
    times.dropWait();
    timers.clearReports();
    timers.clearPaused();
    flush('ended');
  }

  function onError() {
    session.errorKind = errorKindOf(video);
    if (session.startedAt === null) { onPlay(); startedByError = true; } // an error before play starts the session
    if (!hasPlayed) {
      session.neverStarted = true;
      timers.clearNeverStarted();
    }
    flush('interval');
  }

  /** Another file is on its way: what was being watched or waited for ends here. */
  function changeFile() {
    times.closeWatched();
    times.countOpenWait(switching);
    switching = true;
  }

  const unlisten = listenSafely(video, [
    ['play', () => { startedByError = false; onPlay(); }],
    ['playing', onPlaying],
    ['waiting', onWaiting],
    ['pause', onPause],
    ['emptied', () => { if (switching) times.dropWait(); }],
    ['ended', onEnded],
    ['error', onError],
  ]);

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
      session.quality = next;
      session.qualitySwitches += 1;
      changeFile();
    },
    setDelivery(next, reason) {
      if (stopped) return;
      session.delivery = next;
      if (reason) session.fallbackReason = reason;
      changeFile();
      session.errorKind = null;
      if (hasPlayed) return;
      session.neverStarted = false;
      if (startedByError) {
        // nobody asked to play yet: the session opens when they do
        startedByError = false;
        session.startedAt = null;
        timers.clearNeverStarted();
      } else if (session.startedAt !== null) {
        armNeverStarted();
      }
    },
    stop() {
      if (stopped) return;
      flush('stop');
      stopped = true;
      unlisten();
      timers.clearNeverStarted();
      timers.clearReports();
      timers.clearPaused();
    },
  };
}
