// The saves of one player: one at a time, in order, and the last one as it goes away. A stretch closed by a jump back is
// kept until the page saves it: nothing else holds it any more.

import type { createCoverage } from './coverage';
import type { PlayerEvent, SaveReason, WatchedRange } from './events';
import { MIN_SEEK_RANGE_MS, planSave } from './saveSchedule';
import { clamp, toMs } from './time';

/** Times a closed stretch may fail with the rest being saved: from there on it is the server refusing it, not the connection. */
const MAX_REFUSALS = 3;

export function createPlayerSaves(player: {
  coverage: ReturnType<typeof createCoverage>;
  emit: (event: PlayerEvent) => unknown;
  positionS: () => number;
  /** 0 while the file has not said its length. */
  durationS: () => number;
  /** The video played at least once in this player: before that there is nothing to save. */
  played: () => boolean;
  detached: () => boolean;
  /** Where the viewer had stopped. */
  lastSavedMs: number;
}) {
  const { coverage, emit, positionS, durationS } = player;
  let lastSavedMs = player.lastSavedMs;
  let queue: Promise<unknown> = Promise.resolve();
  let inFlight = 0;
  let closed: { range: WatchedRange; refusals: number }[] = [];

  function clampRange(range: WatchedRange | null): WatchedRange | null {
    if (!range) return null;
    const max = durationS() ? toMs(durationS()) : Infinity;
    return { startMs: clamp(range.startMs, 0, max), endMs: clamp(range.endMs, 0, max) };
  }

  /** Asks the page to save; false when it could not. */
  async function ask(reason: SaveReason, positionMs: number, range: WatchedRange | null): Promise<boolean> {
    try {
      if ((await Promise.resolve(emit({ type: 'save', reason, positionMs, range }))) !== true) return false;
    } catch {
      return false;
    }
    if (range && reason !== 'milestone') emit({ type: 'range', range });
    lastSavedMs = positionMs;
    return true;
  }

  /** Sends the stretches closed by jumps that the page has not saved yet; the ones that fail stay for the next save. */
  async function sendClosed(positionMs: number): Promise<void> {
    for (const stretch of [...closed]) {
      if (await ask('seeked', positionMs, stretch.range)) closed = closed.filter(other => other !== stretch);
    }
  }

  /**
   * Saves one at a time, in order, so a slow save never overlaps the next one. The position and the
   * range are taken when the save is asked (a queued save still sends the moment it stands for); with
   * nothing pending the page is asked in the same tick.
   */
  function save(reason: SaveReason): Promise<boolean> {
    const positionMs = toMs(positionS());
    const asked = coverage.open(positionS());
    return next(async () => {
      if (closed.length > 0) await sendClosed(positionMs);
      const plan = planSave({ reason, positionMs, range: clampRange(asked), lastSavedPositionMs: lastSavedMs });
      if (plan) {
        if (!await ask(reason, plan.positionMs, plan.range)) return false;
        if (plan.range) coverage.commit(plan.range);
        closed = closed.filter(stretch => (stretch.refusals += 1) < MAX_REFUSALS);
      }
      return closed.length === 0;
    });
  }

  /** Saves the stretch a jump closed. One too short to be worth a request is let go: dragging the bar makes many. */
  function saveClosed(watched: WatchedRange): void {
    const range = clampRange(watched)!;
    if (range.endMs - range.startMs < MIN_SEEK_RANGE_MS) return;
    closed.push({ range, refusals: 0 });
    void next(async () => { await sendClosed(range.endMs); return closed.length === 0; });
  }

  /** Runs one save after the ones already asked. */
  function next(work: () => Promise<boolean>): Promise<boolean> {
    // before the first play nothing was watched, and a place read before the file loads (0) would undo the resume point
    const run = async () => player.detached() || !player.played() || await work();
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
    if (!player.played()) return;
    const positionMs = toMs(positionS());
    const plan = planSave({ reason: 'leave', positionMs, range: clampRange(coverage.open(positionS())), lastSavedPositionMs: lastSavedMs });
    for (const stretch of closed) void ask('leave', positionMs, stretch.range);
    if (plan) void ask('leave', plan.positionMs, plan.range);
  }

  return { save, saveClosed, saveOnLeaving };
}
