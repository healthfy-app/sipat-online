import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { trackPlaybackQuality, type PlayerQualitySummary } from '../../src/core/quality';
import { env, setup } from './qualityScene';

describe('trackPlaybackQuality', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date('2026-11-14T12:00:00.000Z'));
  });
  afterEach(() => vi.useRealTimers());

  it('fake timers mock performance.now and Date', () => {
    const t0 = performance.now();
    vi.advanceTimersByTime(1000);
    expect(performance.now() - t0).toBe(1000);
    expect(new Date().toISOString()).toBe('2026-11-14T12:00:01.000Z');
  });

  it('measures startup from play to playing', () => {
    const { fire, tracker, last } = setup();
    fire('play');
    vi.advanceTimersByTime(1200);
    fire('playing');
    tracker.flush('leave');
    expect(last().s.startupMs).toBe(1200);
    expect(last().s.neverStarted).toBe(false);
    expect(last().s.startedAt).toBe('2026-11-14T12:00:00.000Z');
    expect(last().s).not.toHaveProperty('lessonId');
    expect(last().s).not.toHaveProperty('playbackSessionId');
    expect(last().s.quality).toBe('720p');
    expect(last().s.timezoneOffsetMinutes).toBe(-180);
    expect(last().s.id).toMatch(/^[0-9a-f-]{36}$/);
  });

  it('counts a stall only after playback started and when it lasts 500 ms', () => {
    const { fire, tracker, last } = setup();
    fire('waiting'); // before first playing: ignored
    fire('play');
    fire('playing');
    fire('waiting');
    vi.advanceTimersByTime(400);
    fire('playing');
    tracker.flush('leave');
    expect(last().s.stallCount).toBe(0);
    expect(last().s.stallMs).toBe(0);
    fire('waiting');
    vi.advanceTimersByTime(800);
    fire('playing');
    tracker.flush('leave');
    expect(last().s.stallCount).toBe(1);
    expect(last().s.stallMs).toBe(800);
    expect(last().s.watchedMs).toBe(0);
  });

  it('counts a stall that is still open at flush without double counting it later', () => {
    const { fire, tracker, last } = setup();
    fire('play');
    fire('playing');
    fire('waiting');
    vi.advanceTimersByTime(2000);
    tracker.flush('leave');
    expect(last().s.stallCount).toBe(1);
    expect(last().s.stallMs).toBeGreaterThanOrEqual(2000);
    fire('playing');
    tracker.flush('leave');
    expect(last().s.stallCount).toBe(1);
    expect(last().s.stallMs).toBeGreaterThanOrEqual(2000);
    expect(last().s.stallMs).toBeLessThan(2100);
  });

  it('does not report an open stall shorter than 500 ms', () => {
    const { fire, tracker, last } = setup();
    fire('play');
    fire('playing');
    fire('waiting');
    vi.advanceTimersByTime(300);
    tracker.flush('leave');
    expect(last().s.stallCount).toBe(0);
    expect(last().s.stallMs).toBe(0);
  });

  it('caps the switch count at the server limit of 1000', () => {
    const { tracker, fire, last } = setup();
    fire('play');
    fire('playing');
    for (let i = 0; i < 1005; i += 1) tracker.setQuality(i % 2 ? '720p' : '480p');
    tracker.flush('leave');
    expect(last().s.qualitySwitches).toBe(1000);
  });

  it('counts a quality switch and ignores the waiting it causes', () => {
    const { video, fire, tracker, last } = setup();
    fire('play');
    fire('playing');
    vi.advanceTimersByTime(3000);
    tracker.setQuality('480p');
    Object.defineProperty(video, 'seeking', { value: true, configurable: true });
    fire('emptied');
    fire('waiting');
    vi.advanceTimersByTime(2000);
    Object.defineProperty(video, 'seeking', { value: false, configurable: true });
    fire('playing');
    tracker.flush('leave');
    expect(last().s.stallCount).toBe(0);
    expect(last().s.stallMs).toBe(0);
    expect(last().s.qualitySwitches).toBe(1);
    expect(last().s.quality).toBe('480p');
    expect(last().s.watchedMs).toBe(3000);
  });

  it('counts a stall after the switch again and tells the page when one ends', () => {
    const stalls: number[] = [];
    const video = document.createElement('video');
    const reports: PlayerQualitySummary[] = [];
    const tracker = trackPlaybackQuality(video, { quality: '720p', environment: env, onReport: s => reports.push(s), onStall: ms => stalls.push(ms) });
    const fire = (name: string) => video.dispatchEvent(new Event(name));
    fire('play'); fire('playing');
    fire('waiting'); vi.advanceTimersByTime(300); fire('playing'); // too short: not counted
    fire('waiting'); vi.advanceTimersByTime(900); fire('playing');
    tracker.setQuality('480p'); fire('waiting'); vi.advanceTimersByTime(5000); fire('playing');
    fire('waiting'); vi.advanceTimersByTime(700); fire('playing');
    tracker.flush('leave');
    expect(stalls).toEqual([900, 700]);
    expect(reports[0]).toMatchObject({ stallCount: 2, qualitySwitches: 1, quality: '480p' });
  });

  it('does not count waiting while seeking', () => {
    const { video, fire, tracker, last } = setup();
    fire('play');
    fire('playing');
    Object.defineProperty(video, 'seeking', { value: true, configurable: true });
    fire('waiting');
    vi.advanceTimersByTime(2000);
    fire('playing');
    tracker.flush('leave');
    expect(last().s.stallCount).toBe(0);
  });

  it('marks never started after 30 seconds without playing and reports it', () => {
    const { fire, reports, last } = setup();
    fire('play');
    vi.advanceTimersByTime(29_999);
    expect(reports).toHaveLength(0);
    vi.advanceTimersByTime(1);
    expect(reports).toHaveLength(1);
    expect(last().reason).toBe('interval');
    expect(last().s.neverStarted).toBe(true);
    expect(last().s.startupMs).toBeNull();
  });
});
