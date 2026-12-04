import { describe, expect, it } from 'vitest';
import { MAX_MILESTONE_GAP_S, MILESTONE_SHARE, MIN_MILESTONE_RANGE_MS, MIN_SEEK_RANGE_MS, createMilestoneWatch, planSave } from '../../src/core/saveSchedule';

describe('saveSchedule', () => {
  it('saves by itself every quarter of the video, never more than two minutes apart', () => {
    expect(MILESTONE_SHARE).toBe(0.25);
    expect(MAX_MILESTONE_GAP_S).toBe(120);
    expect(MIN_MILESTONE_RANGE_MS).toBe(30_000);
    expect(MIN_SEEK_RANGE_MS).toBe(1_000);
  });
  it('tells each milestone once, and the ones behind a resume point in one go', () => {
    const passed = createMilestoneWatch();
    expect(passed(10, 0)).toBe(false); // no length yet
    expect(passed(10, 200)).toBe(false);
    expect(passed(50, 200)).toBe(true);
    expect(passed(51, 200)).toBe(false);
    expect(passed(160, 200)).toBe(true);
    expect(passed(199, 200)).toBe(false);

    // a video of 40 minutes: every two minutes, the last one far enough from the end
    const long = createMilestoneWatch();
    expect(long(119, 2400)).toBe(false);
    expect(long(120, 2400)).toBe(true);
    expect(long(239, 2400)).toBe(false);
    expect(long(240, 2400)).toBe(true);
    expect(long(2290, 2400)).toBe(true);
    expect(long(2399, 2400)).toBe(false);
  });
  it('sends a milestone only with 30 seconds new, never the place alone', () => {
    expect(planSave({ reason: 'milestone', positionMs: 20_000, range: { startMs: 0, endMs: 20_000 }, lastSavedPositionMs: 0 })).toBeNull();
    expect(planSave({ reason: 'milestone', positionMs: 30_000, range: { startMs: 0, endMs: 30_000 }, lastSavedPositionMs: 0 }))
      .toEqual({ positionMs: 30_000, range: { startMs: 0, endMs: 30_000 } });
    expect(planSave({ reason: 'milestone', positionMs: 90_000, range: null, lastSavedPositionMs: 0 })).toBeNull();
  });
  it('sends a jump only with the stretch it closed, from one second', () => {
    expect(planSave({ reason: 'seeked', positionMs: 1000, range: null, lastSavedPositionMs: 4000 })).toBeNull();
    expect(planSave({ reason: 'seeked', positionMs: 4000, range: { startMs: 3500, endMs: 4000 }, lastSavedPositionMs: 0 })).toBeNull();
    expect(planSave({ reason: 'seeked', positionMs: 4000, range: { startMs: 0, endMs: 4000 }, lastSavedPositionMs: 0 }))
      .toEqual({ positionMs: 4000, range: { startMs: 0, endMs: 4000 } });
  });
  it('saves any range when the viewer stops, leaves or reaches the end', () => {
    expect(planSave({ reason: 'pause', positionMs: 5000, range: { startMs: 4700, endMs: 5000 }, lastSavedPositionMs: 0 }))
      .toEqual({ positionMs: 5000, range: { startMs: 4700, endMs: 5000 } });
  });
  it('saves only the position when there is no range', () => {
    expect(planSave({ reason: 'leave', positionMs: 1000, range: null, lastSavedPositionMs: 4000 }))
      .toEqual({ positionMs: 1000, range: null });
  });
  it('does nothing when nothing changed', () => {
    expect(planSave({ reason: 'pause', positionMs: 4000, range: null, lastSavedPositionMs: 4000 })).toBeNull();
  });
});
