// The saves of one player: one at a time, in order, and the last one as it goes away.

import type { createCoverage } from './coverage';
import type { PlayerEvent, SaveReason, WatchedRange } from './events';
import { planSave } from './saveSchedule';
import { clamp, toMs } from './time';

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
      if (player.detached() || !player.played()) return true;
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
    if (!player.played()) return;
    const plan = planSave({ reason: 'leave', positionMs: toMs(positionS()), range: clampRange(coverage.open(positionS())), lastSavedPositionMs: lastSavedMs });
    if (!plan) return;
    try {
      void Promise.resolve(emit({ type: 'save', reason: 'leave', positionMs: plan.positionMs, range: plan.range })).catch(() => undefined);
    } catch {
      // the page may be going away with it
    }
  }

  return { save, saveOnLeaving };
}
