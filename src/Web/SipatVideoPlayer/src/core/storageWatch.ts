// Watches a file that comes from the storage: the start that shows nothing, the wait that does not end.
// What to do about it (the other way, a lighter version) is the player's.

import {
  PROBE_FRESH_MS, PROBE_RECHECK_MS, START_HARD_TIMEOUT_MS, START_TIMEOUT_MS, WAITING_CHECK_MS, WAITING_HARD_MS, WAITING_UNCHECKED_MS,
  checkStorage, foreignOrigin, type FallbackReason,
} from './delivery';
import { createLongWait } from './lighter';
import type { SourceQuality } from './sources';

type Timer = ReturnType<typeof setTimeout>;

const pageVisible = () => typeof document === 'undefined' || document.visibilityState !== 'hidden';

export function createStorageWatch(player: {
  video: HTMLVideoElement;
  /** True while the file comes from the storage and the server was not needed yet: the only time it is watched. */
  guarding: () => boolean;
  /** Asks the file through our server. False: there is no such way. */
  throughServer: (reason: FallbackReason) => boolean;
  /** The address the storage is asked for now. */
  source: () => string | undefined;
  switching: () => boolean;
  /** The version to step down to by itself, or null. */
  lighter: () => SourceQuality | null;
  stepDown: (quality: SourceQuality) => void;
}) {
  const { video, guarding, throughServer } = player;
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
    if (names.includes('waiting')) longWait.stop();
  };
  const trouble = (): FallbackReason | null => starting ? 'timeout' : stalledEvent || waitingLong ? 'stall' : null;

  /** Asks the storage itself. If it does not answer while the video is in trouble, the file comes through the server at once. */
  function askStorage(maxAgeMs: number): boolean {
    const checking = checkStorage(maxAgeMs, foreignOrigin(player.source()));
    if (!checking) return false;
    void checking.then(reachable => {
      const reason = trouble();
      if (!reachable && reason && guarding()) throughServer(reason);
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
      if (!askStorage(0)) { throughServer('timeout'); return; }
      watchdog.startHard = setTimeout(() => {
        watchdog.startHard = null;
        if (starting && guarding() && pageVisible()) throughServer('timeout');
      }, START_HARD_TIMEOUT_MS - START_TIMEOUT_MS);
    }, START_TIMEOUT_MS);
  }

  /** A long wait, on either way: the connection does not carry this version, and waiting it out costs the viewer more. */
  const longWait = createLongWait({
    origin: () => foreignOrigin(player.source()),
    lighter: () => waitingNow && !player.switching() && !starting && !video.paused && pageVisible() ? player.lighter() : null,
    stepDown: lower => player.stepDown(lower),
  });

  /** The video stopped for lack of data: a short stop is the connection, a long one may be the way. */
  function watchWaiting() {
    stop('waiting', 'waitingHard');
    waitingLong = false;
    if (waitingNow) longWait.watch();
    if (!waitingNow || !guarding() || video.paused || starting) return;
    watchdog.waiting = setTimeout(() => {
      watchdog.waiting = null;
      if (!waitingNow || !guarding() || !pageVisible()) return;
      waitingLong = true;
      const asked = askStorage(PROBE_RECHECK_MS);
      watchdog.waitingHard = setTimeout(() => {
        watchdog.waitingHard = null;
        if (waitingNow && guarding() && pageVisible()) throughServer('stall');
      }, (asked ? WAITING_HARD_MS : WAITING_UNCHECKED_MS) - WAITING_CHECK_MS);
    }, WAITING_CHECK_MS);
  }

  return {
    watchStart,
    watchWaiting,
    starting: () => starting,
    waiting: () => waitingNow,
    /** Something of the file came, or the browser chose not to load it yet: the start is no longer watched. */
    startOver() { starting = false; stop('start', 'startHard'); },
    stalled() { stalledEvent = true; askStorage(PROBE_RECHECK_MS); },
    progressed() { stalledEvent = false; },
    ranDry() { waitingNow = true; watchWaiting(); },
    /** It plays, or the viewer paused it: nothing is being waited for. */
    dataBack() { waitingNow = false; waitingLong = false; stop('waiting', 'waitingHard'); },
    /** Seen again: what was left unwatched while hidden is watched from now. */
    seenAgain() {
      if (starting && watchdog.start === null && watchdog.startHard === null) watchStart();
      if (waitingNow && watchdog.waiting === null && watchdog.waitingHard === null) watchWaiting();
    },
    /** Every watch ends, and what it had seen is forgotten: another file is asked, or the player goes. */
    reset() {
      stop('start', 'startHard', 'waiting', 'waitingHard');
      starting = false; stalledEvent = false; waitingNow = false; waitingLong = false;
    },
  };
}
