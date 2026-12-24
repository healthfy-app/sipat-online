import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { attachPlayer, type AttachedPlayer } from '../../src/core/attach';
import type { PlayerEvent } from '../../src/core/events';
import { makeVideo, flush, playTo, pauseAt, saving } from './attachScene';

let player: AttachedPlayer | undefined;
beforeEach(() => { vi.useFakeTimers(); });
afterEach(() => { player?.detach(); player = undefined; vi.useRealTimers(); });

const saves = (events: PlayerEvent[]) => events.filter(event => event.type === 'save');

describe('attachPlayer', () => {
  it('emits save with the watched range on pause and commits it when the page saved', async () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { onEvent: saving(events, true) });
    playTo(h, 0, 4); pauseAt(h, 4);
    await flush();
    expect(saves(events)).toEqual([{ type: 'save', reason: 'pause', positionMs: 4000, range: { startMs: 0, endMs: 4000 } }]);
    expect(events.some(event => event.type === 'paused')).toBe(true);
    expect(events.some(event => event.type === 'range')).toBe(true);

    events.length = 0;
    playTo(h, 4, 6); pauseAt(h, 6);
    await flush();
    expect(saves(events)).toEqual([{ type: 'save', reason: 'pause', positionMs: 6000, range: { startMs: 4000, endMs: 6000 } }]);
  });

  it('keeps the range when the page could not save', async () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { onEvent: saving(events, false) });
    playTo(h, 0, 4); pauseAt(h, 4); await flush();
    playTo(h, 4, 6); pauseAt(h, 6); await flush();
    expect(saves(events).map(event => event.type === 'save' && event.range)).toEqual([
      { startMs: 0, endMs: 4000 }, { startMs: 0, endMs: 6000 },
    ]);
  });

  it('ignores time updates while paused or seeking', async () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { onEvent: saving(events, true) });
    playTo(h, 0, 2);
    h.define('seeking', true); h.define('currentTime', 40); h.video.dispatchEvent(new Event('timeupdate'));
    h.define('seeking', false); h.define('paused', true); h.video.dispatchEvent(new Event('timeupdate'));
    pauseAt(h, 2); await flush();
    expect(saves(events)).toEqual([{ type: 'save', reason: 'pause', positionMs: 2000, range: { startMs: 0, endMs: 2000 } }]);
  });

  it('closes the range and saves it once when the viewer drags back inside what was watched', async () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { rules: { watchInOrder: true }, furthest: 20, onEvent: saving(events, true) });
    playTo(h, 0, 4);
    // a drag along the bar moves the video many times: only the first closes something new
    for (const at of [3, 2.5, 2, 1.5, 1]) { h.define('currentTime', at); h.video.dispatchEvent(new Event('seeking')); }
    h.video.dispatchEvent(new Event('seeked'));
    await flush();
    expect(saves(events)).toEqual([{ type: 'save', reason: 'seeked', positionMs: 4000, range: { startMs: 0, endMs: 4000 } }]);
  });

  it('keeps what a jump back closed until the page saves it', async () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    let online = false;
    player = attachPlayer(h.video, { onEvent: event => { events.push(event); return event.type === 'save' ? Promise.resolve(online) : undefined; } });
    playTo(h, 0, 10);
    h.define('currentTime', 5); h.video.dispatchEvent(new Event('seeking'));
    await flush();
    events.length = 0; online = true;
    playTo(h, 5, 8); pauseAt(h, 8);
    await flush();
    expect(saves(events)).toEqual([
      { type: 'save', reason: 'seeked', positionMs: 8000, range: { startMs: 0, endMs: 10_000 } },
      { type: 'save', reason: 'pause', positionMs: 8000, range: { startMs: 5000, endMs: 8000 } },
    ]);
  });

  it('sends what a jump back closed and was not saved when detached', async () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    const attached = attachPlayer(h.video, { onEvent: saving(events, false) });
    playTo(h, 0, 10);
    h.define('currentTime', 5); h.video.dispatchEvent(new Event('seeking'));
    await flush();
    events.length = 0;
    attached.detach();
    expect(saves(events)).toContainEqual({ type: 'save', reason: 'leave', positionMs: 5000, range: { startMs: 0, endMs: 10_000 } });
  });

  it('lets go of a closed stretch the server refuses while the rest is saved', async () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { onEvent: event => { events.push(event); return event.type === 'save' ? Promise.resolve(event.reason !== 'seeked') : undefined; } });
    playTo(h, 0, 10);
    h.define('currentTime', 5); h.video.dispatchEvent(new Event('seeking'));
    await flush();
    for (const at of [6, 7]) { h.define('currentTime', at); await expect(player.requestSave('pause')).resolves.toBe(false); }
    h.define('currentTime', 8);
    await expect(player.requestSave('pause')).resolves.toBe(true);
  });

  it('saves by itself only at the milestones, never on a timer', async () => {
    const h = makeVideo(60); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { onEvent: saving(events, true) });
    playTo(h, 0, 29);
    await vi.advanceTimersByTimeAsync(60_000);
    expect(saves(events)).toEqual([]); // a quarter passed with 15 seconds new: it waits for more
    playTo(h, 29, 30);
    await flush();
    expect(saves(events)).toEqual([{ type: 'save', reason: 'milestone', positionMs: 30_000, range: { startMs: 0, endMs: 30_000 } }]);
  });

  it('saves nothing before the video played, so leaving early keeps the resume point', async () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { resumeAt: 12, furthest: 12, onEvent: saving(events, true) });
    await player.requestSave('leave'); // the file has not loaded: the video says 0
    player.detach(); player = undefined;
    expect(saves(events)).toEqual([]);
  });

  it('flushes quality before saving when the tab is hidden or the page is left', async () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { onEvent: saving(events, true) });
    h.video.dispatchEvent(new Event('play')); playTo(h, 0, 3);
    Object.defineProperty(document, 'visibilityState', { configurable: true, value: 'hidden' });
    try { document.dispatchEvent(new Event('visibilitychange')); } finally { Reflect.deleteProperty(document, 'visibilityState'); }
    await flush();
    h.define('currentTime', 5);
    await player.requestSave('leave');
    expect(events.filter(event => event.type === 'quality' || event.type === 'save').map(event =>
      event.type === 'quality' ? `quality:${event.reason}` : event.type === 'save' ? `save:${event.reason}` : '')).toEqual([
      'quality:hidden', 'save:hidden', 'quality:leave', 'save:leave',
    ]);
  });

  it('does not flush quality for the other save reasons', async () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { onEvent: saving(events, true) });
    h.video.dispatchEvent(new Event('play')); playTo(h, 0, 3);
    await player.requestSave('pause');
    expect(events.some(event => event.type === 'quality')).toBe(false);
  });

  it('sends the last quality report and what was not saved when detached', () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    const attached = attachPlayer(h.video, { onEvent: saving(events, true) });
    h.video.dispatchEvent(new Event('play')); playTo(h, 0, 3);
    attached.detach();
    expect(events.filter(event => event.type === 'quality').map(event => event.type === 'quality' && event.reason)).toEqual(['stop']);
    // the back button, a page that closes the player: nobody waits, so it goes at once
    expect(saves(events)).toEqual([{ type: 'save', reason: 'leave', positionMs: 3000, range: { startMs: 0, endMs: 3000 } }]);
  });

  it('asks the page to save right away when no save is pending', () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    player = attachPlayer(h.video, { onEvent: saving(events, true) });
    playTo(h, 0, 2); pauseAt(h, 2);
    // no await: the page sends the range in the same tick, as it did before the player moved
    expect(saves(events)).toEqual([{ type: 'save', reason: 'pause', positionMs: 2000, range: { startMs: 0, endMs: 2000 } }]);
  });

  it('keeps the moment a save was asked while an earlier one is still pending', async () => {
    const h = makeVideo(); const events: PlayerEvent[] = [];
    let finish!: (saved: boolean) => void;
    let first = true;
    player = attachPlayer(h.video, { onEvent: event => {
      events.push(event);
      if (event.type !== 'save') return undefined;
      if (first) { first = false; return new Promise<boolean>(resolve => { finish = resolve; }); }
      return Promise.resolve(true);
    } });
    playTo(h, 0, 2); pauseAt(h, 2);
    h.define('paused', false); h.define('currentTime', 3.9);
    const ended = player.requestSave('ended');
    h.define('currentTime', 0); // the next lesson's video may already be loading
    finish(true);
    await ended;
    expect(saves(events)).toEqual([
      { type: 'save', reason: 'pause', positionMs: 2000, range: { startMs: 0, endMs: 2000 } },
      { type: 'save', reason: 'ended', positionMs: 3900, range: { startMs: 0, endMs: 3900 } },
    ]);
  });

  it('stops listening when detached', async () => {
    const h = makeVideo(); const onEvent = vi.fn();
    const attached = attachPlayer(h.video, { onEvent });
    attached.detach();
    playTo(h, 0, 4); pauseAt(h, 4);
    await vi.advanceTimersByTimeAsync(20_000);
    expect(onEvent).not.toHaveBeenCalled();
  });
});
