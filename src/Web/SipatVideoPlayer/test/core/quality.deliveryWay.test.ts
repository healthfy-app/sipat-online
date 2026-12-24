import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { trackPlaybackQuality, type PlayerQualitySummary } from '../../src/core/quality';
import { env, setup } from './qualityScene';

describe('trackPlaybackQuality', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date('2026-11-14T12:00:00.000Z'));
  });
  afterEach(() => vi.useRealTimers());

  it('says which way the file came, from the storage unless told otherwise', () => {
    const { fire, tracker, last } = setup();
    fire('play'); fire('playing');
    tracker.flush('leave');
    expect(last().s).toMatchObject({ delivery: 'storage', fallbackReason: null });

    const video = document.createElement('video');
    const reports: PlayerQualitySummary[] = [];
    const held = trackPlaybackQuality(video, {
      quality: 'single', delivery: 'server', fallbackReason: 'probe', environment: env, onReport: (s) => reports.push(s),
    });
    video.dispatchEvent(new Event('play')); video.dispatchEvent(new Event('playing'));
    held.flush('leave');
    expect(reports[0]).toMatchObject({ delivery: 'server', fallbackReason: 'probe' });
  });

  it('a change of way keeps why it was needed, counts the stop that led to it and not the wait for the other file', () => {
    const { fire, tracker, last } = setup();
    fire('play'); fire('playing');
    vi.advanceTimersByTime(5000);
    fire('waiting');
    vi.advanceTimersByTime(2000);
    tracker.setDelivery('server', 'stall');
    // the other file loads: this wait is ours, not the video's
    fire('emptied'); fire('waiting');
    vi.advanceTimersByTime(4000);
    fire('playing');
    vi.advanceTimersByTime(1000);
    tracker.flush('leave');
    expect(last().s).toMatchObject({ delivery: 'server', fallbackReason: 'stall', stallCount: 1, stallMs: 2000, watchedMs: 6000, qualitySwitches: 0 });

    // back to the storage (the server failed): why the server was needed is still told
    tracker.setDelivery('storage', null);
    tracker.flush('leave');
    expect(last().s).toMatchObject({ delivery: 'storage', fallbackReason: 'stall' });
  });

  it('a change of way forgets the error of the way that failed', () => {
    const { video, fire, tracker, reports, last } = setup();
    fire('play');
    vi.advanceTimersByTime(3000);
    Object.defineProperty(video, 'error', { value: { code: 2 }, configurable: true });
    fire('error');
    expect(last().s).toMatchObject({ errorKind: 'network', neverStarted: true });

    tracker.setDelivery('server', 'error');
    vi.advanceTimersByTime(1000);
    fire('playing');
    tracker.flush('leave');
    // the playback started 4 s after the viewer asked: the time the way that failed took is in it
    expect(last().s).toMatchObject({ errorKind: null, neverStarted: false, startupMs: 4000, delivery: 'server', fallbackReason: 'error' });
    expect(reports.every(report => report.s.id === reports[0].s.id)).toBe(true);
  });

  it('a way that failed before anybody asked to play does not open the playback', () => {
    const { video, fire, tracker, reports, last } = setup();
    Object.defineProperty(video, 'error', { value: { code: 2 }, configurable: true });
    fire('error');
    expect(reports).toHaveLength(1);
    tracker.setDelivery('server', 'error');
    vi.advanceTimersByTime(60_000);
    expect(reports).toHaveLength(1); // nothing is "never started": nobody asked to play

    fire('play');
    vi.advanceTimersByTime(700);
    fire('playing');
    tracker.flush('leave');
    expect(last().s).toMatchObject({ errorKind: null, neverStarted: false, startupMs: 700, startedAt: '2026-11-14T12:01:00.000Z' });
  });

  it('a file that never comes by the other way either is still reported as never started', () => {
    const { video, fire, tracker, last } = setup();
    fire('play');
    Object.defineProperty(video, 'error', { value: { code: 2 }, configurable: true });
    fire('error');
    tracker.setDelivery('server', 'error');
    vi.advanceTimersByTime(30_000);
    expect(last().s).toMatchObject({ neverStarted: true, errorKind: null, delivery: 'server' });
  });
});
