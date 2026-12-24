import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { attachPlayer, type AttachedPlayer } from '../../src/core/attach';
import type { PlayerEvent } from '../../src/core/events';
import { makeVideo, type Harness, flush, playTo, pauseAt, saving } from './attachScene';

let player: AttachedPlayer | undefined;
beforeEach(() => { vi.useFakeTimers(); });
afterEach(() => { player?.detach(); player = undefined; vi.useRealTimers(); });

const saves = (events: PlayerEvent[]) => events.filter(event => event.type === 'save');

describe('attachPlayer quality switch', () => {
  const sources = [{ src: '/720.mp4', quality: '720p' as const }, { src: '/480.mp4', quality: '480p' as const }];
  const stall = (h: Harness, ms: number) => {
    h.video.dispatchEvent(new Event('waiting')); vi.advanceTimersByTime(ms); h.video.dispatchEvent(new Event('playing'));
  };
  const open = (events: PlayerEvent[], extra: Partial<Parameters<typeof attachPlayer>[1]> = {}) => {
    const h = makeVideo();
    h.video.src = '/720.mp4';
    player = attachPlayer(h.video, { rules: { watchInOrder: true }, furthest: 30, sources, quality: '720p', preference: () => 'auto', onEvent: saving(events, true), ...extra });
    return h;
  };

  it('switches to 480p keeping position, lock and coverage', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    h.video.dispatchEvent(new Event('play')); playTo(h, 19, 20);
    stall(h, 600); vi.advanceTimersByTime(10_000); // first stall
    stall(h, 600); // second stall, within the minute
    await flush();
    expect(h.video.src).toMatch(/\/480\.mp4$/);
    expect(events).toContainEqual({ type: 'qualityChange', quality: '480p', automatic: true });

    // the browser starts the new file at 0 and loads it
    events.length = 0;
    h.define('currentTime', 0); h.video.dispatchEvent(new Event('emptied')); h.video.dispatchEvent(new Event('pause')); h.video.dispatchEvent(new Event('timeupdate'));
    h.define('duration', 60); h.video.dispatchEvent(new Event('loadedmetadata'));
    expect(h.video.currentTime).toBe(20);
    h.video.dispatchEvent(new Event('seeking')); h.video.dispatchEvent(new Event('seeked'));
    expect(h.video.play).toHaveBeenCalled();
    h.define('paused', false); h.video.dispatchEvent(new Event('playing'));
    for (let t = 21; t <= 29; t++) { h.define('currentTime', t); h.video.dispatchEvent(new Event('timeupdate')); }

    h.define('currentTime', 45); h.video.dispatchEvent(new Event('seeking'));
    expect(h.video.currentTime).toBe(30);
    expect(events).toContainEqual({ type: 'seekBlocked' });
    expect(player!.unlocked()).toBe(30);

    // a real save after the switch: the range starts where the viewer was, never at 0
    events.length = 0;
    pauseAt(h, 30); await flush();
    const sent = saves(events).flatMap(event => event.type === 'save' ? [event] : []);
    expect(sent).toEqual([{ type: 'save', reason: 'pause', positionMs: 30_000, range: { startMs: 20_000, endMs: 30_000 } }]);

    await player!.requestSave('leave');
    const report = events.find(event => event.type === 'quality');
    expect(report && report.type === 'quality' && report.summary).toMatchObject({ quality: '480p', qualitySwitches: 1, stallCount: 2 });
  });

  it('keeps what was watched before the switch when its save failed: it goes with the next one', async () => {
    const events: PlayerEvent[] = []; let online = false;
    const h = open(events, { onEvent: event => { events.push(event); return event.type === 'save' ? Promise.resolve(online) : undefined; } });
    h.video.dispatchEvent(new Event('play')); playTo(h, 10, 20);
    player!.switchQuality('480p'); await flush();
    h.define('currentTime', 0); h.video.dispatchEvent(new Event('loadedmetadata')); h.video.dispatchEvent(new Event('seeked'));
    online = true; events.length = 0;
    playTo(h, 20, 25); pauseAt(h, 25); await flush();
    expect(saves(events)).toEqual([{ type: 'save', reason: 'pause', positionMs: 25_000, range: { startMs: 10_000, endMs: 25_000 } }]);
  });

  it('does not step down automatically when the viewer chose 720p', async () => {
    const events: PlayerEvent[] = []; const h = open(events, { preference: () => '720p' });
    h.video.dispatchEvent(new Event('play')); playTo(h, 0, 3);
    stall(h, 600); stall(h, 600); stall(h, 600);
    await flush();
    expect(h.video.src).toMatch(/\/720\.mp4$/);
    expect(events.some(event => event.type === 'qualityChange')).toBe(false);
  });

  it('assigns the new file once per switch, automatic or manual', async () => {
    const assigned: string[] = [];
    const events: PlayerEvent[] = []; const h = open(events);
    const descriptor = Object.getOwnPropertyDescriptor(HTMLMediaElement.prototype, 'src')!;
    Object.defineProperty(h.video, 'src', { configurable: true, get: () => descriptor.get!.call(h.video), set: (value: string) => { assigned.push(value); descriptor.set!.call(h.video, value); } });
    h.video.dispatchEvent(new Event('play')); playTo(h, 0, 3);
    stall(h, 600); stall(h, 600);
    expect(assigned).toEqual(['/480.mp4']);
    player!.switchQuality('720p');
    expect(assigned).toEqual(['/480.mp4', '/720.mp4']);
  });

  it('steps down only once per session', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    h.video.dispatchEvent(new Event('play')); playTo(h, 0, 3);
    stall(h, 600); stall(h, 600);
    h.define('duration', 60); h.video.dispatchEvent(new Event('loadedmetadata')); h.video.dispatchEvent(new Event('seeked'));
    stall(h, 600); stall(h, 600);
    expect(events.filter(event => event.type === 'qualityChange')).toHaveLength(1);
  });

  it('switchQuality changes the file on request, once, and the report carries 480p with one switch', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    h.video.dispatchEvent(new Event('play')); playTo(h, 0, 3);
    player!.switchQuality('480p');
    player!.switchQuality('480p');
    expect(h.video.src).toMatch(/\/480\.mp4$/);
    expect(events.filter(event => event.type === 'qualityChange')).toEqual([{ type: 'qualityChange', quality: '480p', automatic: false }]);
    await player!.requestSave('leave');
    const report = events.find(event => event.type === 'quality');
    expect(report && report.type === 'quality' && report.summary).toMatchObject({ quality: '480p', qualitySwitches: 1 });
  });
});
