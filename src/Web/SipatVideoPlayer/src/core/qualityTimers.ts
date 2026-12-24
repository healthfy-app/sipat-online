// The timers of the quality meter: a play that never starts, the report of every minute and a long pause.

const NEVER_STARTED_MS = 30_000;
const INTERVAL_MS = 60_000;
const PAUSED_MS = 30_000;

export function createQualityTimers() {
  let neverStartedTimer: ReturnType<typeof setTimeout> | null = null;
  let intervalTimer: ReturnType<typeof setInterval> | null = null;
  let pausedTimer: ReturnType<typeof setTimeout> | null = null;

  function clearNeverStarted() {
    if (neverStartedTimer !== null) clearTimeout(neverStartedTimer);
    neverStartedTimer = null;
  }
  function clearReports() {
    if (intervalTimer !== null) clearInterval(intervalTimer);
    intervalTimer = null;
  }
  function clearPaused() {
    if (pausedTimer !== null) clearTimeout(pausedTimer);
    pausedTimer = null;
  }

  return {
    clearNeverStarted,
    clearReports,
    clearPaused,
    armNeverStarted(due: () => void) {
      clearNeverStarted();
      neverStartedTimer = setTimeout(() => { neverStartedTimer = null; due(); }, NEVER_STARTED_MS);
    },
    startReports(due: () => void) {
      if (intervalTimer !== null) return;
      intervalTimer = setInterval(due, INTERVAL_MS);
    },
    armPaused(due: () => void) {
      clearPaused();
      pausedTimer = setTimeout(() => { pausedTimer = null; due(); }, PAUSED_MS);
    },
  };
}
