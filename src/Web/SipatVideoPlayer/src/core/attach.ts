import type { AttachOptions, AttachedPlayer, ListenToVideo } from './attachTypes';
import { createCheckpointWatcher, watchCheckpoints, type CheckpointWatcher } from './checkpoints';
import { createCoverage } from './coverage';
import { createFileSwitch } from './fileSwitch';
import type { PlayerErrorKind, PlayerEvent, SaveReason } from './events';
import { followLoading } from './followLoading';
import { followViewing } from './followViewing';
import { clampSeek, unlockedSeconds } from './rules';
import { trackPlaybackQuality } from './quality';
import { createPlayerSaves } from './playerSaves';
import { createRendition } from './rendition';
import { createStorageWatch } from './storageWatch';
import { clamp, toMs } from './time';

export type { AttachOptions, AttachedPlayer } from './attachTypes';

const errorKind = (code: number | undefined): PlayerErrorKind => code === 2 ? 'network' : code === 3 ? 'decode' : 'source';

/** Wires a real `<video>` to the pure core: coverage, rules, save schedule, checkpoints and the quality meter. */
export function attachPlayer(video: HTMLVideoElement, options: AttachOptions): AttachedPlayer {
  const rules = options.rules ?? {};
  const coverage = createCoverage(options.furthest ?? 0);
  const watcher: CheckpointWatcher = createCheckpointWatcher({ reopenOnRewind: options.reopenOnRewind ?? true });
  const cleanups: Array<() => void> = [];
  let activityOpen = false;
  let detached = false;
  const file = createFileSwitch(video, {
    fixedSpeed: () => rules.fixedSpeed,
    onFinished: position => coverage.onFileChanged(position), // the range goes on where the viewer was, never at 0
  });
  const emit = (event: PlayerEvent) => { if (!detached) return options.onEvent(event); };
  const durationS = () => Number.isFinite(video.duration) && video.duration > 0 ? video.duration : 0;
  const positionS = () => { const duration = durationS(); return file.current()?.position ?? clamp(video.currentTime, 0, duration || Infinity); };
  const unlocked = () => {
    const duration = durationS();
    return duration ? unlockedSeconds(rules, coverage.furthestS, video.currentTime, duration) : 0;
  };

  const { save, saveClosed, saveOnLeaving } = createPlayerSaves({
    coverage, emit, positionS, durationS,
    played: () => viewing.played(),
    detached: () => detached,
    lastSavedMs: toMs(options.resumeAt ?? 0),
  });
  const rendition = createRendition(video, {
    options, file, positionS, emit, requestSave,
    detached: () => detached,
    tracker: () => tracker,
    watch: () => watch,
  });

  // Registered before the quality meter, and in the capture phase (an error on a <source> child does not bubble
  // to the <video>): an error the other way can still answer for is heard by nobody else.
  const onError = (event: Event) => {
    if (event.target !== video) {
      const sources = video.querySelectorAll('source');
      if (event.target !== sources[sources.length - 1]) return;
    }
    const other = rendition.otherWay();
    if (other) {
      // what failed was the way, not the video: the same file is asked by the other one
      event.stopImmediatePropagation();
      rendition.reroute(other, 'error');
      return;
    }
    emit({ type: 'error', kind: errorKind(video.error?.code) });
  };
  video.addEventListener('error', onError, true);
  cleanups.push(() => video.removeEventListener('error', onError, true));

  const tracker = trackPlaybackQuality(video, {
    ...rendition.measured(),
    onStall: () => rendition.stalled(),
    onReport: (summary, reason) => { emit({ type: 'quality', summary, reason }); },
  });

  function requestSave(reason: SaveReason): Promise<boolean> {
    if (reason === 'hidden' || reason === 'leave') tracker.flush(reason);
    return save(reason);
  }

  const on: ListenToVideo = (name, handler) => {
    video.addEventListener(name, handler);
    cleanups.push(() => video.removeEventListener(name, handler));
  };

  const watch = createStorageWatch({
    video,
    guarding: rendition.guarding,
    throughServer: reason => rendition.reroute('server', reason),
    source: rendition.source,
    switching: () => !!file.current(),
    lighter: rendition.nextDown,
    stepDown: lower => rendition.switchTo(lower, true),
  });

  followLoading(video, on, { rendition, watch, file, rules, resumeAt: () => options.resumeAt });
  const viewing = followViewing(video, on, { rules, coverage, file, watch, emit, durationS, positionS, save, saveClosed });

  const onVisibility = () => {
    if (document.visibilityState === 'hidden') { void requestSave('hidden'); return; }
    watch.seenAgain();
  };
  document.addEventListener('visibilitychange', onVisibility);
  cleanups.push(() => document.removeEventListener('visibilitychange', onVisibility));

  if (options.pauseAtCheckpoints ?? true) {
    cleanups.push(watchCheckpoints(video, {
      checkpoints: () => file.current() ? [] : (options.checkpoints ?? (() => []))(),
      reopenOnRewind: options.reopenOnRewind ?? true,
      onDue: checkpoint => { activityOpen = true; video.pause(); emit({ type: 'checkpoint', id: checkpoint.id }); },
    }, watcher));
  }

  // The file may have failed, or have been asked, before we attached.
  if (video.error) {
    const other = rendition.otherWay();
    if (other) rendition.reroute(other, 'error');
  } else if (video.networkState === 2 /* NETWORK_LOADING */ && video.readyState < 1) {
    watch.watchStart();
  }

  return {
    unlocked,
    seekTo(seconds) {
      const duration = durationS();
      if (!duration) return;
      const limit = unlocked();
      const result = clampSeek(seconds, limit);
      if (result.blocked) emit({ type: 'seekBlocked' });
      video.currentTime = clamp(result.seconds, 0, limit);
    },
    requestSave,
    retry: rendition.askAgain,
    switchQuality: quality => rendition.switchTo(quality, false),
    resumeAfterActivity() {
      if (!activityOpen) return;
      activityOpen = false;
      void video.play()?.catch(() => undefined);
    },
    firedCheckpoints: () => watcher.fired(),
    delivery: rendition.delivery,
    detach() {
      if (detached) return;
      tracker.stop(); // its last report still reaches the page
      saveOnLeaving();
      file.dispose();
      watch.reset();
      detached = true;
      cleanups.forEach(cleanup => cleanup());
    },
  };
}
