// The time of a playback session: how much was watched and how much was waited for.

const MIN_STALL_MS = 500;

export function createPlaybackTimes() {
  let stallCount = 0;
  let stallMs = 0;
  let watchedMs = 0;
  let playingSince: number | null = null;
  let waitingSince: number | null = null;

  const now = () => performance.now();

  function count(duration: number): boolean {
    if (duration < MIN_STALL_MS) return false;
    stallCount += 1;
    stallMs += duration;
    return true;
  }

  return {
    startWatching() { if (playingSince === null) playingSince = now(); },
    closeWatched() {
      if (playingSince !== null) {
        watchedMs += now() - playingSince;
        playingSince = null;
      }
    },
    startWait() { if (waitingSince === null) waitingSince = now(); },
    /** The wait is over with nothing to count: the viewer paused, or the file changed. */
    dropWait() { waitingSince = null; },
    /** The wait ended in playback. Gives how long it was when it counts as a stall, and null when it does not. */
    endWait(): number | null {
      if (waitingSince === null) return null;
      const duration = now() - waitingSince;
      waitingSince = null;
      return count(duration) ? duration : null;
    },
    /** A wait cut short by another file was the viewer's to wait through: it counts, up to this moment (the wait for the new file does not). */
    countOpenWait(loading: boolean) {
      const duration = waitingSince === null || loading ? 0 : now() - waitingSince;
      waitingSince = null;
      count(duration);
    },
    totals() {
      const t = now();
      // A stall still open at flush is reported without touching the accumulators,
      // so the real 'playing' that closes it later does not count it twice.
      const openStall = waitingSince !== null ? t - waitingSince : 0;
      const reportOpen = openStall >= MIN_STALL_MS;
      return {
        watchedMs: watchedMs + (playingSince !== null ? t - playingSince : 0),
        stallCount: stallCount + (reportOpen ? 1 : 0),
        stallMs: stallMs + (reportOpen ? openStall : 0),
      };
    },
  };
}
