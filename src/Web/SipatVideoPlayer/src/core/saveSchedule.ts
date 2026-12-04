import type { SaveReason, WatchedRange } from './events';

/**
 * Where a playing video saves by itself: every quarter of it, and never more than two minutes apart, so a long video
 * the browser loses at once (the battery ran out, the app was closed) loses two minutes at most. The end saves when
 * the video ends, and pausing, jumping back, hiding the page and leaving save too. A few requests per video instead
 * of one every few seconds, which with thousands watching at once is what the server could not take.
 */
export const MILESTONE_SHARE = 0.25;
export const MAX_MILESTONE_GAP_S = 120;
/** A milestone sends only when at least this much is new since the last save: a short video saves when it stops or ends. */
export const MIN_MILESTONE_RANGE_MS = 30_000;
/** A jump sends what it closes only from this long: dragging the bar moves the video many times, each with nothing new. */
export const MIN_SEEK_RANGE_MS = 1_000;

/**
 * Says when the playback passed a milestone it had not passed yet in this player: each one asks once. The milestones
 * are whole steps of a quarter of the video, or of two minutes when that is shorter (up to 8 minutes, a quarter, half
 * and three quarters in). None is closer to the end than a milestone's 30 seconds, as the end saves by itself.
 */
export function createMilestoneWatch(): (positionS: number, durationS: number) => boolean {
  let passed = 0;
  return (positionS, durationS) => {
    if (!(durationS > 0) || !(positionS > 0)) return false;
    const step = Math.min(durationS * MILESTONE_SHARE, MAX_MILESTONE_GAP_S);
    const last = Math.floor((durationS - MIN_MILESTONE_RANGE_MS / 1000) / step);
    const reached = Math.min(Math.floor(positionS / step), last);
    if (reached <= passed) return false;
    passed = reached;
    return true;
  };
}

export function planSave(input: {
  reason: SaveReason; positionMs: number; range: WatchedRange | null; lastSavedPositionMs: number;
}): { positionMs: number; range: WatchedRange | null } | null {
  const { reason, positionMs, range } = input;
  const length = range === null ? 0 : range.endMs - range.startMs;
  // on its own, a milestone or a jump only sends what was watched, and only when it is worth a request
  if (reason === 'milestone') return length >= MIN_MILESTONE_RANGE_MS ? { positionMs, range } : null;
  if (reason === 'seeked') return length >= MIN_SEEK_RANGE_MS ? { positionMs, range } : null;
  // the viewer stopped, left or reached the end: anything new goes, even only the point where they are
  const hasRange = length >= 1;
  if (!hasRange && Math.abs(positionMs - input.lastSavedPositionMs) < 1) return null;
  return { positionMs, range: hasRange ? range : null };
}
