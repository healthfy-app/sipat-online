import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { trackPlaybackQuality, type FlushReason, type PlayerQualitySummary } from '../../src/core/quality';
import { env, setup } from './qualityScene';

describe('trackPlaybackQuality', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date('2026-11-14T12:00:00.000Z'));
  });
  afterEach(() => vi.useRealTimers());

  it('reports every 60 seconds while playing, 30 seconds after a pause, and on ended', () => {
    const { video, fire, reports, last } = setup();
    fire('play');
    fire('playing');
    vi.advanceTimersByTime(60_000);
    expect(reports.map((r) => r.reason)).toEqual(['interval']);
    expect(last().s.watchedMs).toBe(60_000);
    Object.defineProperty(video, 'paused', { value: true, configurable: true });
    fire('pause');
    vi.advanceTimersByTime(29_999);
    expect(reports).toHaveLength(1);
    vi.advanceTimersByTime(1);
    expect(reports.map((r) => r.reason)).toEqual(['interval', 'paused']);
    Object.defineProperty(video, 'paused', { value: false, configurable: true });
    fire('playing');
    vi.advanceTimersByTime(5000);
    fire('ended');
    expect(last().reason).toBe('ended');
    expect(last().s.watchedMs).toBe(65_000);
    vi.advanceTimersByTime(120_000);
    expect(reports).toHaveLength(3);
  });

  it('does not report a pause that was resumed', () => {
    const { fire, reports } = setup();
    fire('play');
    fire('playing');
    fire('pause');
    vi.advanceTimersByTime(10_000);
    fire('play');
    fire('playing');
    vi.advanceTimersByTime(20_000);
    expect(reports).toHaveLength(0);
  });

  it('reports nothing before the first play for non-error events', () => {
    const { fire, tracker, reports } = setup();
    fire('loadedmetadata');
    fire('waiting');
    fire('pause');
    tracker.flush('leave');
    tracker.stop();
    vi.advanceTimersByTime(200_000);
    expect(reports).toHaveLength(0);
  });

  it('an error before the first play starts the session and reports it', () => {
    const { video, fire, reports, last } = setup();
    vi.advanceTimersByTime(5000);
    Object.defineProperty(video, 'error', { value: { code: 4 }, configurable: true });
    fire('error');
    expect(reports).toHaveLength(1);
    expect(last().reason).toBe('interval');
    expect(last().s.neverStarted).toBe(true);
    expect(last().s.errorKind).toBe('source');
    expect(last().s.startedAt).toBe('2026-11-14T12:00:05.000Z');
    vi.advanceTimersByTime(60_000);
    expect(reports).toHaveLength(1);
  });

  it('reports a video that already has an error when the tracker is created', () => {
    const video = document.createElement('video');
    Object.defineProperty(video, 'error', { value: { code: 3 }, configurable: true });
    const reports: PlayerQualitySummary[] = [];
    trackPlaybackQuality(video, {
      quality: 'single',
      environment: env,
      onReport: (s) => reports.push(s),
    });
    expect(reports).toHaveLength(1);
    expect(reports[0].neverStarted).toBe(true);
    expect(reports[0].errorKind).toBe('decode');
  });

  it('treats a video that is already playing as if play just fired', () => {
    const video = document.createElement('video');
    Object.defineProperty(video, 'paused', { value: false, configurable: true });
    const reports: Array<{ s: PlayerQualitySummary; reason: FlushReason }> = [];
    const tracker = trackPlaybackQuality(video, {
      quality: 'single',
      environment: env,
      onReport: (s, reason) => reports.push({ s, reason }),
    });
    vi.advanceTimersByTime(800);
    video.dispatchEvent(new Event('playing'));
    vi.advanceTimersByTime(60_000);
    expect(reports).toHaveLength(1);
    expect(reports[0].s.startedAt).toBe('2026-11-14T12:00:00.000Z');
    expect(reports[0].s.startupMs).toBe(800);
    tracker.stop();
    expect(reports[1].reason).toBe('stop');
  });

  it('works without crypto.randomUUID', () => {
    const original = crypto.randomUUID;
    Object.defineProperty(crypto, 'randomUUID', { value: undefined, configurable: true });
    try {
      const { fire, tracker, last } = setup();
      fire('play');
      tracker.flush('leave');
      expect(last().s.id).toMatch(
        /^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/,
      );
    } finally {
      Object.defineProperty(crypto, 'randomUUID', { value: original, configurable: true });
    }
  });

  it.each([
    [2, 'network'],
    [3, 'decode'],
    [4, 'source'],
    [1, 'unknown'],
    [99, 'unknown'],
  ])('reads the error kind from media error code %i', (code, kind) => {
    const { video, fire, last, reports } = setup();
    fire('play');
    Object.defineProperty(video, 'error', { value: { code }, configurable: true });
    fire('error');
    expect(last().s.errorKind).toBe(kind);
    expect(last().s.neverStarted).toBe(true);
    expect(reports).toHaveLength(1);
  });

  it('stop reports once and removes its listeners', () => {
    const { fire, tracker, reports } = setup();
    fire('play');
    fire('playing');
    vi.advanceTimersByTime(1000);
    tracker.stop();
    expect(reports).toHaveLength(1);
    expect(reports[0].reason).toBe('stop');
    tracker.stop();
    fire('waiting');
    fire('ended');
    vi.advanceTimersByTime(300_000);
    expect(reports).toHaveLength(1);
  });

  it('survives a throwing onReport', () => {
    const video = document.createElement('video');
    const tracker = trackPlaybackQuality(video, {
      quality: 'single',
      environment: env,
      onReport: () => {
        throw new Error('boom');
      },
    });
    video.dispatchEvent(new Event('play'));
    video.dispatchEvent(new Event('playing'));
    expect(() => video.dispatchEvent(new Event('ended'))).not.toThrow();
    expect(() => tracker.stop()).not.toThrow();
  });

  it('keeps the summary inside the server ranges', () => {
    const { fire, tracker, last } = setup();
    fire('play');
    fire('playing');
    vi.advanceTimersByTime(7 * 3600 * 1000);
    tracker.flush('leave');
    expect(last().s.watchedMs).toBe(21_600_000);
    expect(Number.isInteger(last().s.startupMs)).toBe(true);
  });
});
