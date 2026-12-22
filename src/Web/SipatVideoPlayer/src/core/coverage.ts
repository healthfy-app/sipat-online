import type { WatchedRange } from './events';

export interface Coverage {
  readonly furthestS: number;
  onPlaying(currentS: number): void;
  /** A sample while playing. A jump the browser did not announce as a seek closes the range so far: it is returned, to be saved. */
  onTimeUpdate(currentS: number): WatchedRange | null;
  onSeeking(currentS: number): WatchedRange | null;
  /** The same place in another file: what was watched and not saved yet stays open, and goes with the next save. */
  onFileChanged(currentS: number): void;
  open(positionS: number): WatchedRange | null;
  commit(range: WatchedRange): void;
}

const ms = (s: number) => Math.floor(s * 1000);

export function createCoverage(furthestS: number): Coverage {
  let furthest = furthestS;
  let startMs: number | null = null;
  let lastSample: number | null = null;

  return {
    get furthestS() { return furthest; },
    onPlaying(currentS) {
      if (startMs === null || lastSample === null || Math.abs(currentS - lastSample) > 0.5)
        startMs = ms(currentS);
      lastSample = currentS;
    },
    onTimeUpdate(currentS) {
      if (lastSample === null || startMs === null) {
        startMs = ms(currentS);
        lastSample = currentS;
        return null;
      }
      let closed: WatchedRange | null = null;
      if (currentS < lastSample || currentS - lastSample > 5) {
        // saves are far apart: what was watched before the jump is handed over instead of dropped
        closed = { startMs, endMs: ms(lastSample) };
        startMs = ms(currentS);
      } else if (currentS > furthest) furthest = currentS;
      lastSample = currentS;
      return closed;
    },
    onSeeking(currentS) {
      const closed = lastSample !== null && startMs !== null
        ? { startMs, endMs: ms(lastSample) } : null;
      startMs = ms(currentS);
      lastSample = currentS;
      return closed;
    },
    onFileChanged(currentS) {
      startMs ??= ms(currentS);
      lastSample = currentS;
    },
    open(positionS) {
      return startMs === null ? null : { startMs, endMs: ms(positionS) };
    },
    commit(range) {
      if (startMs === range.startMs) startMs = range.endMs;
    },
  };
}
