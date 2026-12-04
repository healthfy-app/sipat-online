import { createCheckpointWatcher, watchCheckpoints, type Checkpoint, type CheckpointWatcher } from './checkpoints';
import { createCoverage } from './coverage';
import {
  PROBE_FRESH_MS, PROBE_RECHECK_MS, START_HARD_TIMEOUT_MS, START_TIMEOUT_MS, WAITING_CHECK_MS, WAITING_HARD_MS, WAITING_UNCHECKED_MS,
  checkStorage, foreignOrigin, holdServer, liftServerHold, readServerHold, type Delivery, type FallbackReason,
} from './delivery';
import type { PlayerErrorKind, PlayerEvent, PlayerEventHandler, SaveReason, WatchedRange } from './events';
import { bounceNativeSeek, clampSeek, enforcedRate, unlockedSeconds, type PlayerRules } from './rules';
import { trackPlaybackQuality, type QualityLabel } from './quality';
import { createMilestoneWatch, planSave } from './saveSchedule';
import { addressOf, availableQualities, createDowngradeWatch, lighterForServer, lowerQuality, type QualityPreference, type SourceQuality, type VideoSource } from './sources';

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
  /** With 'auto' (and a 480p to go to) repeated stalls in 720p step down by themselves. */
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

type Timer = ReturnType<typeof setTimeout>;

const toMs = (seconds: number) => Math.floor(seconds * 1000);
const clamp = (value: number, min: number, max: number) => Math.min(max, Math.max(min, value));
const errorKind = (code: number | undefined): PlayerErrorKind => code === 2 ? 'network' : code === 3 ? 'decode' : 'source';
const pageVisible = () => typeof document === 'undefined' || document.visibilityState !== 'hidden';

/** True when the element was given the source's address through the server (the page asks the first file). */
function startedThroughServer(video: HTMLVideoElement, source: VideoSource | undefined): boolean {
  if (!source?.fallback) return false;
  try {
    return new URL(source.fallback, document.baseURI).href === (video.currentSrc || video.src);
  } catch {
    return false;
  }
}

/** Wires a real `<video>` to the pure core: coverage, rules, save schedule, checkpoints and the quality meter. */
export function attachPlayer(video: HTMLVideoElement, options: AttachOptions): AttachedPlayer {
  const rules = options.rules ?? {};
  const coverage = createCoverage(options.furthest ?? 0);
  const watcher: CheckpointWatcher = createCheckpointWatcher({ reopenOnRewind: options.reopenOnRewind ?? true });
  const cleanups: Array<() => void> = [];
  let lastSavedMs = toMs(options.resumeAt ?? 0);
  let activityOpen = false;
  let detached = false;
  let currentQuality: QualityLabel = options.quality ?? 'single';
  // While another file loads, currentTime is 0 and the browser fires events that mean nothing to the viewer.
  let switching: { position: number; resume: boolean; seeking: boolean; timer: Timer | null } | null = null;
  const downgrade = createDowngradeWatch({ bottom: availableQualities(options.sources ?? []).at(-1) });
  let queue: Promise<unknown> = Promise.resolve();
  let inFlight = 0;
  let played = false; // the video played at least once in this player: before that there is nothing to save

  /** The source of a quality; a lone source answers for 'single'. */
  const sourceOf = (label: QualityLabel): VideoSource | undefined => {
    const all = options.sources ?? [];
    return all.find(source => source.quality === label) ?? (all.length === 1 ? all[0] : undefined);
  };

  // ---- Which way the file comes (see delivery.ts).
  let delivery: Delivery = startedThroughServer(video, sourceOf(currentQuality)) ? 'server' : 'storage';
  // Each way is tried once per player: when both failed the error is the video's, and it is shown.
  const tried = new Set<Delivery>([delivery]);
  // The way the tab should remember once the file it was changed to really arrives.
  let arriving: { delivery: Delivery; reason: FallbackReason } | null = null;
  let metadataSeen = video.readyState >= 1; // of any file: before it there is no position to keep
  let fileReady = metadataSeen; // of the file asked now
  let starting = false; // a file was asked from the storage and nothing of it came yet
  let stalledEvent = false; // the browser says the storage stopped sending
  let waitingNow = false; // the video is stopped for lack of data
  let waitingLong = false; // ...and has been for a while
  const watchdog: Record<'start' | 'startHard' | 'waiting' | 'waitingHard', Timer | null> = { start: null, startHard: null, waiting: null, waitingHard: null };
  const stop = (...names: Array<keyof typeof watchdog>) => {
    for (const name of names) {
      const timer = watchdog[name];
      if (timer !== null) clearTimeout(timer);
      watchdog[name] = null;
    }
  };

  const emit = (event: PlayerEvent) => { if (!detached) return options.onEvent(event); };
  const durationS = () => Number.isFinite(video.duration) && video.duration > 0 ? video.duration : 0;
  const positionS = () => { const duration = durationS(); return switching ? switching.position : clamp(video.currentTime, 0, duration || Infinity); };
  const unlocked = () => {
    const duration = durationS();
    return duration ? unlockedSeconds(rules, coverage.furthestS, video.currentTime, duration) : 0;
  };

  function clampRange(range: WatchedRange | null): WatchedRange | null {
    if (!range) return null;
    const max = durationS() ? toMs(durationS()) : Infinity;
    return { startMs: clamp(range.startMs, 0, max), endMs: clamp(range.endMs, 0, max) };
  }

  /**
   * Saves one at a time, in order, so a slow save never overlaps the next one. The position and the
   * range are taken when the save is asked (a queued save still sends the moment it stands for); with
   * nothing pending the page is asked in the same tick.
   */
  function save(reason: SaveReason, snapshot?: { positionMs: number; range: WatchedRange | null }): Promise<boolean> {
    const positionMs = snapshot ? snapshot.positionMs : toMs(positionS());
    const asked = snapshot ? snapshot.range : coverage.open(positionS());
    const run = async (): Promise<boolean> => {
      // before the first play nothing was watched, and a place read before the file loads (0) would undo the resume point
      if (detached || !played) return true;
      const range = clampRange(asked);
      const plan = planSave({ reason, positionMs, range, lastSavedPositionMs: lastSavedMs });
      if (!plan) return true;
      let saved = false;
      try { saved = (await Promise.resolve(emit({ type: 'save', reason, positionMs: plan.positionMs, range: plan.range }))) === true; } catch { saved = false; }
      if (!saved) return false;
      if (plan.range) {
        coverage.commit(plan.range);
        if (reason !== 'milestone') emit({ type: 'range', range: plan.range });
      }
      lastSavedMs = plan.positionMs;
      return true;
    };
    const start = () => run().finally(() => { inFlight -= 1; });
    inFlight += 1;
    const result = inFlight === 1 ? start() : queue.then(start, start);
    queue = result.catch(() => undefined);
    return result;
  }

  /**
   * The last save, when the player goes away with what was watched still unsaved (the back button, a page that
   * closes it): sent at once, as nothing will be here to wait for it or to send it again.
   */
  function saveOnLeaving() {
    if (!played) return;
    const plan = planSave({ reason: 'leave', positionMs: toMs(positionS()), range: clampRange(coverage.open(positionS())), lastSavedPositionMs: lastSavedMs });
    if (!plan) return;
    try {
      void Promise.resolve(emit({ type: 'save', reason: 'leave', positionMs: plan.positionMs, range: plan.range })).catch(() => undefined);
    } catch {
      // the page may be going away with it
    }
  }

  const canReroute = (to: Delivery) => !detached && delivery !== to && !tried.has(to) && !!sourceOf(currentQuality)?.fallback;
  /** True while the file comes from the storage and the server was not needed yet: the only time it is watched. */
  const guarding = () => delivery === 'storage' && canReroute('server');
  const trouble = (): FallbackReason | null => starting ? 'timeout' : stalledEvent || waitingLong ? 'stall' : null;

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

  const tracker = trackPlaybackQuality(video, {
    quality: currentQuality,
    delivery,
    fallbackReason: delivery === 'server' ? readServerHold()?.reason ?? 'probe' : null,
    onStall: () => {
      if (options.preference?.() !== 'auto' || currentQuality === 'single') return;
      const lower = lowerQuality(options.sources ?? [], currentQuality);
      if (lower && downgrade.recordStall(performance.now(), currentQuality)) switchTo(lower, true);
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

  function finishSwitch(started: NonNullable<typeof switching>) {
    if (switching !== started) return;
    if (started.timer !== null) clearTimeout(started.timer);
    switching = null;
    coverage.onSeeking(started.position); // the range starts again where the viewer was, never at 0
    if (started.resume) void video.play()?.catch(() => undefined);
  }

  function switchTo(quality: SourceQuality, automatic: boolean) {
    if (detached || quality === currentQuality) return;
    const target = options.sources?.find(source => source.quality === quality);
    if (!target) return;
    const started = switching ?? { position: positionS(), resume: !video.paused, seeking: false, timer: null };
    if (!switching) void requestSave('pause'); // takes the range up to here before the file changes
    if (started.timer !== null) clearTimeout(started.timer);
    started.seeking = false; started.timer = null;
    switching = started;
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
    // through our server the 720p takes the place of the 1080p, in this same change of file (see lighterForServer)
    const lighter = to === 'server' && currentQuality !== 'single'
      ? lighterForServer(options.sources ?? [], currentQuality, options.preference?.() ?? 'auto')
      : null;
    const steppedTo = lighter && sourceOf(lighter)?.fallback ? lighter : null;
    if (steppedTo) currentQuality = steppedTo;
    const source = sourceOf(currentQuality)!;
    stop('start', 'startHard', 'waiting', 'waitingHard');
    starting = false; stalledEvent = false; waitingNow = false; waitingLong = false;
    const started = switching ?? {
      // before any file arrived there is no position to keep: the video starts where it would have started
      position: metadataSeen ? positionS() : options.resumeAt ?? 0,
      resume: !video.paused, seeking: false, timer: null,
    };
    if (!switching && metadataSeen) void requestSave('pause'); // takes the range up to here before the file changes
    if (started.timer !== null) clearTimeout(started.timer);
    started.seeking = false; started.timer = null;
    switching = started;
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

  /** Asks the storage itself. If it does not answer while the video is in trouble, the file comes through the server at once. */
  function askStorage(maxAgeMs: number): boolean {
    const checking = checkStorage(maxAgeMs, foreignOrigin(sourceOf(currentQuality)?.src));
    if (!checking) return false;
    void checking.then(reachable => {
      const reason = trouble();
      if (!reachable && reason && guarding()) reroute('server', reason);
    });
    return true;
  }

  /** A file was asked from the storage: it has a time to show something. */
  function watchStart() {
    stop('start', 'startHard');
    starting = guarding();
    if (!starting) return;
    askStorage(PROBE_FRESH_MS);
    watchdog.start = setTimeout(() => {
      watchdog.start = null;
      // a hidden page may not be loading at all (the browser waits for it to be seen): it is watched again then
      if (!starting || !guarding() || !pageVisible()) return;
      // nothing of the file so far: the storage is asked now, and with no storage to ask this wait is answer enough
      if (!askStorage(0)) { reroute('server', 'timeout'); return; }
      watchdog.startHard = setTimeout(() => {
        watchdog.startHard = null;
        if (starting && guarding() && pageVisible()) reroute('server', 'timeout');
      }, START_HARD_TIMEOUT_MS - START_TIMEOUT_MS);
    }, START_TIMEOUT_MS);
  }

  /** The video stopped for lack of data: a short stop is the connection, a long one may be the way. */
  function watchWaiting() {
    stop('waiting', 'waitingHard');
    waitingLong = false;
    if (!waitingNow || !guarding() || video.paused || starting) return;
    watchdog.waiting = setTimeout(() => {
      watchdog.waiting = null;
      if (!waitingNow || !guarding() || !pageVisible()) return;
      waitingLong = true;
      const asked = askStorage(PROBE_RECHECK_MS);
      watchdog.waitingHard = setTimeout(() => {
        watchdog.waitingHard = null;
        if (waitingNow && guarding() && pageVisible()) reroute('server', 'stall');
      }, (asked ? WAITING_HARD_MS : WAITING_UNCHECKED_MS) - WAITING_CHECK_MS);
    }, WAITING_CHECK_MS);
  }

  const onMetadata = () => {
    metadataSeen = true; fileReady = true; starting = false;
    stop('start', 'startHard');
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
    if (switching) {
      const started = switching;
      if (rules.fixedSpeed) video.playbackRate = 1;
      if (started.position > 0 && started.position < video.duration) {
        started.seeking = true;
        // some browsers never report the seek: do not stay in the switch forever
        started.timer = setTimeout(() => finishSwitch(started), 3000);
        video.currentTime = started.position;
      } else finishSwitch(started);
      return;
    }
    const resumeAt = options.resumeAt ?? 0;
    if (resumeAt > 0 && resumeAt < video.duration) video.currentTime = resumeAt;
    if (rules.fixedSpeed) video.playbackRate = 1;
    // The viewer pressed play while the file was still being asked: the start is over, and from here on it is the
    // wait for data that is watched (the browser does not say "waiting" a second time for the same wait).
    if (waitingNow && !video.paused) watchWaiting();
  };
  on('loadedmetadata', onMetadata);
  if (video.readyState >= 1) onMetadata(); // metadata may have arrived before we attached
  on('loadstart', () => { fileReady = false; watchStart(); });
  // the browser chose not to load yet (no preload, a phone saving data): that is not the storage failing
  on('suspend', () => { if (!fileReady) { starting = false; stop('start', 'startHard'); } });
  // ...and the file is asked when the viewer plays
  on('play', () => { if (!fileReady && !starting) watchStart(); });
  on('stalled', () => {
    if (!fileReady || !guarding()) return;
    stalledEvent = true;
    askStorage(PROBE_RECHECK_MS);
  });
  on('progress', () => { stalledEvent = false; });
  on('waiting', () => { waitingNow = true; watchWaiting(); });
  on('ratechange', () => {
    const rate = enforcedRate(rules, video.playbackRate);
    if (rate !== video.playbackRate) video.playbackRate = rate;
  });
  on('playing', () => {
    stalledEvent = false; waitingNow = false; waitingLong = false;
    stop('waiting', 'waitingHard');
    if (switching) return;
    played = true;
    coverage.onPlaying(video.currentTime);
    emit({ type: 'playing' });
  });
  const passedMilestone = createMilestoneWatch();
  on('timeupdate', () => {
    if (switching || video.paused || video.seeking) return;
    const position = clamp(video.currentTime, 0, durationS() || Infinity);
    // a jump the browser did not announce: the stretch before it is saved like a seek's
    const jumped = coverage.onTimeUpdate(position);
    if (jumped) void save('seeked', { positionMs: jumped.endMs, range: jumped });
    if (passedMilestone(position, durationS())) void save('milestone');
  });
  on('seeking', () => {
    if (switching) return;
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
    if (switching?.seeking) finishSwitch(switching);
  });
  on('pause', () => {
    waitingNow = false; waitingLong = false;
    stop('waiting', 'waitingHard');
    if (switching) return;
    emit({ type: 'paused' });
    void save('pause');
  });
  on('ended', () => { if (switching) return; void save('ended').then(() => { emit({ type: 'ended' }); }); });

  const onVisibility = () => {
    if (document.visibilityState === 'hidden') { void requestSave('hidden'); return; }
    // seen again: what was left unwatched while hidden is watched from now
    if (starting && watchdog.start === null && watchdog.startHard === null) watchStart();
    if (waitingNow && watchdog.waiting === null && watchdog.waitingHard === null) watchWaiting();
  };
  document.addEventListener('visibilitychange', onVisibility);
  cleanups.push(() => document.removeEventListener('visibilitychange', onVisibility));

  if (options.pauseAtCheckpoints ?? true) {
    cleanups.push(watchCheckpoints(video, {
      checkpoints: () => switching ? [] : (options.checkpoints ?? (() => []))(),
      reopenOnRewind: options.reopenOnRewind ?? true,
      onDue: checkpoint => { activityOpen = true; video.pause(); emit({ type: 'checkpoint', id: checkpoint.id }); },
    }, watcher));
  }

  // The file may have failed, or have been asked, before we attached.
  if (video.error) {
    const other: Delivery = delivery === 'storage' ? 'server' : 'storage';
    if (canReroute(other)) reroute(other, 'error');
  } else if (video.networkState === 2 /* NETWORK_LOADING */ && video.readyState < 1) {
    watchStart();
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
      if (switching?.timer) clearTimeout(switching.timer);
      stop('start', 'startHard', 'waiting', 'waitingHard');
      detached = true;
      cleanups.forEach(cleanup => cleanup());
    },
  };
}
