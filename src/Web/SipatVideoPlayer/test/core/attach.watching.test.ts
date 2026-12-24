import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { attachPlayer, type AttachedPlayer } from '../../src/core/attach';
import type { PlayerEvent } from '../../src/core/events';
import { makeVideo, flush, playTo, saving } from './attachScene';

let player: AttachedPlayer | undefined;
beforeEach(() => { vi.useFakeTimers(); });
afterEach(() => { player?.detach(); player = undefined; vi.useRealTimers(); });

describe('attachPlayer', () => {
  it('sends a native seek beyond the unlocked point back and reports it', async () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { rules: { watchInOrder: true }, furthest: 5, onEvent: saving(events, true) });
    h.define('currentTime', 30); h.video.dispatchEvent(new Event('seeking'));
    await flush();
    expect(h.video.currentTime).toBe(5);
    expect(events).toEqual([{ type: 'seekBlocked' }]);
  });

  it('seekTo clamps to the unlocked point and reports a blocked jump', () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { rules: { watchInOrder: true }, furthest: 10, onEvent: saving(events, true) });
    expect(player.unlocked()).toBe(10);
    player.seekTo(40);
    expect(h.video.currentTime).toBe(10);
    expect(events).toEqual([{ type: 'seekBlocked' }]);
    player.seekTo(4);
    expect(h.video.currentTime).toBe(4);
  });

  it('applies the resume point and the fixed speed when metadata loads', () => {
    const h = makeVideo();
    player = attachPlayer(h.video, { rules: { fixedSpeed: true }, resumeAt: 12, furthest: 12, onEvent: () => undefined });
    h.define('playbackRate', 2);
    h.video.dispatchEvent(new Event('loadedmetadata'));
    expect(h.video.currentTime).toBe(12);
    expect(h.video.playbackRate).toBe(1);
    h.define('playbackRate', 1.5); h.video.dispatchEvent(new Event('ratechange'));
    expect(h.video.playbackRate).toBe(1);
  });

  it('pauses at a checkpoint and reports it', () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { checkpoints: () => [{ id: 'a', seconds: 5, title: 'Quiz', done: false }], onEvent: saving(events, true) });
    playTo(h, 0, 6);
    expect(h.video.pause).toHaveBeenCalledOnce();
    expect(events.filter(event => event.type === 'checkpoint')).toEqual([{ type: 'checkpoint', id: 'a' }]);
  });

  it('only reports checkpoints for markers when told not to pause', () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, {
      pauseAtCheckpoints: false, checkpoints: () => [{ id: 'a', seconds: 5, title: 'Quiz', done: false }], onEvent: saving(events, true),
    });
    playTo(h, 0, 6);
    expect(h.video.pause).not.toHaveBeenCalled();
    expect(events.some(event => event.type === 'checkpoint')).toBe(false);
  });

  it('resumes playing after the activity closes', () => {
    const h = makeVideo();
    player = attachPlayer(h.video, { checkpoints: () => [{ id: 'a', seconds: 5, title: 'Quiz', done: false }], onEvent: () => undefined });
    playTo(h, 0, 6);
    player.resumeAfterActivity();
    expect(h.video.play).toHaveBeenCalledOnce();
    player.resumeAfterActivity();
    expect(h.video.play).toHaveBeenCalledOnce();
  });

  it('maps media errors to kinds', () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { onEvent: saving(events, true) });
    Object.defineProperty(h.video, 'error', { configurable: true, value: { code: 3 } });
    h.video.dispatchEvent(new Event('error'));
    expect(events.filter(event => event.type !== 'quality')).toEqual([{ type: 'error', kind: 'decode' }]);
    // an error before playing still reaches the quality report, as a session that never started
    const quality = events.find(event => event.type === 'quality');
    expect(quality?.type === 'quality' && quality.summary).toMatchObject({ errorKind: 'decode', neverStarted: true });
  });

  it('reports quality summaries without app data', async () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { onEvent: saving(events, true) });
    h.video.dispatchEvent(new Event('play')); playTo(h, 0, 3);
    await player.requestSave('leave');
    const quality = events.filter(event => event.type === 'quality');
    expect(quality).toHaveLength(1);
    const [report] = quality;
    if (report.type !== 'quality') throw new Error('not a quality event');
    expect(report.reason).toBe('leave');
    expect(report.summary.quality).toBe('single');
    expect(report.summary).not.toHaveProperty('lessonId');
    expect(report.summary).not.toHaveProperty('playbackSessionId');
  });
});
