import type { AttachOptions, AttachedPlayer } from './attachTypes';
import { createCheckpointWatcher, watchCheckpoints, type CheckpointWatcher } from './checkpoints';
import { createCoverage } from './coverage';
import { createFileSwitch } from './fileSwitch';
import { PROBE_FRESH_MS, checkStorage, foreignOrigin, holdServer, liftServerHold, readServerHold, storageReachable, type Delivery, type FallbackReason } from './delivery';
import type { PlayerErrorKind, PlayerEvent, SaveReason } from './events';
import { rememberLighter } from './lighter';
import { bounceNativeSeek, clampSeek, enforcedRate, unlockedSeconds } from './rules';
import { trackPlaybackQuality, type QualityLabel } from './quality';
import { createMilestoneWatch } from './saveSchedule';
import { createPlayerSaves } from './playerSaves';
import { createStorageWatch } from './storageWatch';
import { clamp, toMs } from './time';
import { addressOf, availableQualities, createDowngradeWatch, lighterForServer, lowerQuality, sourceFor, startedThroughServer, type SourceQuality } from './sources';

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
  let currentQuality: QualityLabel = options.quality ?? 'single';
  const file = createFileSwitch(video, {
    fixedSpeed: () => rules.fixedSpeed,
    onFinished: position => coverage.onFileChanged(position), // the range goes on where the viewer was, never at 0
  });
  const downgrade = createDowngradeWatch({ bottom: availableQualities(options.sources ?? []).at(-1) });
  let played = false; // the video played at least once in this player: before that there is nothing to save

  const sourceOf = (label: QualityLabel) => sourceFor(options.sources ?? [], label);

  // ---- Which way the file comes (see delivery.ts).
  let delivery: Delivery = startedThroughServer(video, sourceOf(currentQuality)) ? 'server' : 'storage';
  // Each way is tried once per player: when both failed the error is the video's, and it is shown.
  const tried = new Set<Delivery>([delivery]);
  // The way the tab should remember once the file it was changed to really arrives.
  let arriving: { delivery: Delivery; reason: FallbackReason } | null = null;
  let metadataSeen = video.readyState >= 1; // of any file: before it there is no position to keep
  let fileReady = metadataSeen; // of the file asked now
  const emit = (event: PlayerEvent) => { if (!detached) return options.onEvent(event); };
  const durationS = () => Number.isFinite(video.duration) && video.duration > 0 ? video.duration : 0;
  const positionS = () => { const duration = durationS(); return file.current()?.position ?? clamp(video.currentTime, 0, duration || Infinity); };
  const unlocked = () => {
    const duration = durationS();
    return duration ? unlockedSeconds(rules, coverage.furthestS, video.currentTime, duration) : 0;
  };

  const { save, saveOnLeaving } = createPlayerSaves({
    coverage, emit, positionS, durationS,
    played: () => played,
    detached: () => detached,
    lastSavedMs: toMs(options.resumeAt ?? 0),
  });

  const canReroute = (to: Delivery) => !detached && delivery !== to && !tried.has(to) && !!sourceOf(currentQuality)?.fallback;
  /** True while the file comes from the storage and the server was not needed yet: the only time it is watched. */
  const guarding = () => delivery === 'storage' && canReroute('server');

  // Registered before the quality meter, and in the capture phase (an error on a <source> child does not bubble
  // to the <video>): an error the other way can still answer for is heard by nobody else.
  const onError = (event: Event) => {
    if (event.target !== video) {
      const sources = video.querySelectorAll('source');
      if (event.target !== sources[sources.length - 1]) return;
    }
    const other: Delivery = delivery === 'storage' ? 'server' : 'storage';
    if (canReroute(other)) {
      // what failed was the way, not the video: the same file is asked by the other one
      event.stopImmediatePropagation();
      reroute(other, 'error');
      return;
    }
    emit({ type: 'error', kind: errorKind(video.error?.code) });
  };
  video.addEventListener('error', onError, true);
  cleanups.push(() => video.removeEventListener('error', onError, true));

  /** The version to step down to by itself, or null: nothing lighter, or the viewer chose this one. */
  const nextDown = () => options.preference?.() === 'auto' && currentQuality !== 'single' ? lowerQuality(options.sources ?? [], currentQuality) : null;

  const tracker = trackPlaybackQuality(video, {
    quality: currentQuality,
    delivery,
    fallbackReason: delivery === 'server' ? readServerHold()?.reason ?? 'probe' : null,
    onStall: () => {
      const lower = nextDown();
      if (lower && currentQuality !== 'single' && downgrade.recordStall(performance.now(), currentQuality)) switchTo(lower, true);
    },
    onReport: (summary, reason) => { emit({ type: 'quality', summary, reason }); },
  });

  function requestSave(reason: SaveReason): Promise<boolean> {
    if (reason === 'hidden' || reason === 'leave') tracker.flush(reason);
    return save(reason);
  }

  const on = <K extends keyof HTMLVideoElementEventMap>(name: K, handler: () => void) => {
    video.addEventListener(name, handler);
    cleanups.push(() => video.removeEventListener(name, handler));
  };

  function switchTo(quality: SourceQuality, automatic: boolean) {
    if (detached || quality === currentQuality) return;
    const target = options.sources?.find(source => source.quality === quality);
    if (!target) return;
    if (automatic) rememberLighter(quality); // the next videos of this tab start here
    // takes the range up to here before the file changes
    file.begin(() => ({ position: positionS(), resume: !video.paused }), () => { void requestSave('pause'); });
    tracker.setQuality(quality);
    currentQuality = quality;
    video.src = addressOf(target, delivery);
    emit({ type: 'qualityChange', quality, automatic });
  }

  /**
   * Asks the same file by the other way, from the same point, playing if it was playing. Nothing is shown
   * to the viewer: it is the mechanism of a quality change, with the quality kept.
   */
  function reroute(to: Delivery, reason: FallbackReason): boolean {
    if (!canReroute(to)) return false;
    // through our server a lighter version takes the place of this one, in this same change of file (see lighterForServer)
    const slow = reason !== 'error' && storageReachable() === true;
    const lighter = to === 'server' && currentQuality !== 'single'
      ? lighterForServer(options.sources ?? [], currentQuality, options.preference?.() ?? 'auto', slow)
      : null;
    const steppedTo = lighter && sourceOf(lighter)?.fallback ? lighter : null;
    if (steppedTo) currentQuality = steppedTo;
    if (steppedTo && slow) rememberLighter(steppedTo);
    const source = sourceOf(currentQuality)!;
    watch.reset();
    file.begin(
      // before any file arrived there is no position to keep: the video starts where it would have started
      () => ({ position: metadataSeen ? positionS() : options.resumeAt ?? 0, resume: !video.paused }),
      // takes the range up to here before the file changes
      () => { if (metadataSeen) void requestSave('pause'); },
    );
    delivery = to;
    tried.add(to);
    arriving = { delivery: to, reason };
    // the way first: it is what counts the stop that led here, which a change of quality alone would put aside
    tracker.setDelivery(to, to === 'server' ? reason : null);
    if (steppedTo) tracker.setQuality(steppedTo);
    video.src = addressOf(source, to);
    if (steppedTo) emit({ type: 'qualityChange', quality: steppedTo, automatic: true });
    emit({ type: 'delivery', delivery: to, reason });
    return true;
  }

  const watch = createStorageWatch({
    video,
    guarding,
    throughServer: reason => reroute('server', reason),
    source: () => sourceOf(currentQuality)?.src,
    switching: () => !!file.current(),
    lighter: nextDown,
    stepDown: lower => switchTo(lower, true),
  });

  const onMetadata = () => {
    metadataSeen = true; fileReady = true;
    watch.startOver();
    if (arriving) {
      // The file came by the way it was changed to: the next videos of this tab start there.
      const { delivery: way, reason } = arriving;
      arriving = null;
      if (way === 'storage') liftServerHold();
      else {
        // A storage out of reach is held by the check itself, which also frees the tab once it answers again.
        // One that answers the check and still did not deliver the video is left alone for a good while.
        const checking = checkStorage(PROBE_FRESH_MS, foreignOrigin(sourceOf(currentQuality)?.src));
        if (!checking) holdServer(reason);
        else void checking.then(reachable => { if (reachable) holdServer(reason); });
      }
    }
    if (file.arrived()) return;
    const resumeAt = options.resumeAt ?? 0;
    if (resumeAt > 0 && resumeAt < video.duration) video.currentTime = resumeAt;
    if (rules.fixedSpeed) video.playbackRate = 1;
    // The viewer pressed play while the file was still being asked: the start is over, and from here on it is the
    // wait for data that is watched (the browser does not say "waiting" a second time for the same wait).
    if (watch.waiting() && !video.paused) watch.watchWaiting();
  };
  on('loadedmetadata', onMetadata);
  if (video.readyState >= 1) onMetadata(); // metadata may have arrived before we attached
  on('loadstart', () => { fileReady = false; watch.watchStart(); });
  // the browser chose not to load yet (no preload, a phone saving data): that is not the storage failing
  on('suspend', () => { if (!fileReady) watch.startOver(); });
  // ...and the file is asked when the viewer plays
  on('play', () => { if (!fileReady && !watch.starting()) watch.watchStart(); });
  on('stalled', () => {
    if (!fileReady || !guarding()) return;
    watch.stalled();
  });
  on('progress', () => { watch.progressed(); });
  on('waiting', () => { watch.ranDry(); });
  on('ratechange', () => {
    const rate = enforcedRate(rules, video.playbackRate);
    if (rate !== video.playbackRate) video.playbackRate = rate;
  });
  on('playing', () => {
    watch.progressed();
    watch.dataBack();
    if (file.current()) return;
    played = true;
    coverage.onPlaying(video.currentTime);
    emit({ type: 'playing' });
  });
  const passedMilestone = createMilestoneWatch();
  on('timeupdate', () => {
    if (file.current() || video.paused || video.seeking) return;
    const position = clamp(video.currentTime, 0, durationS() || Infinity);
    // a jump the browser did not announce: the stretch before it is saved like a seek's
    const jumped = coverage.onTimeUpdate(position);
    if (jumped) void save('seeked', { positionMs: jumped.endMs, range: jumped });
    if (passedMilestone(position, durationS())) void save('milestone');
  });
  on('seeking', () => {
    if (file.current()) return;
    const back = bounceNativeSeek(rules, video.currentTime, coverage.furthestS);
    if (back !== null) {
      video.currentTime = back;
      emit({ type: 'seekBlocked' });
      return;
    }
    const closed = coverage.onSeeking(positionS());
    if (closed) void save('seeked', { positionMs: closed.endMs, range: closed });
  });
  // the seek itself sends nothing: what it closed went at 'seeking', and the new place goes with the next save
  on('seeked', () => {
    file.seeked();
  });
  on('pause', () => {
    watch.dataBack();
    if (file.current()) return;
    emit({ type: 'paused' });
    void save('pause');
  });
  on('ended', () => { if (file.current()) return; void save('ended').then(() => { emit({ type: 'ended' }); }); });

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
    const other: Delivery = delivery === 'storage' ? 'server' : 'storage';
    if (canReroute(other)) reroute(other, 'error');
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
    switchQuality: quality => switchTo(quality, false),
    resumeAfterActivity() {
      if (!activityOpen) return;
      activityOpen = false;
      void video.play()?.catch(() => undefined);
    },
    firedCheckpoints: () => watcher.fired(),
    delivery: () => delivery,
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
