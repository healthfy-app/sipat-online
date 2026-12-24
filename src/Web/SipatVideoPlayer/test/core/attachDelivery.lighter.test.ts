import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { attachPlayer, type AttachedPlayer } from '../../src/core/attach';
import { PROBE_RECHECK_MS, WAITING_CHECK_MS, WAITING_LIGHTER_MS, WAITING_UNCHECKED_MS, holdServer, resetDelivery } from '../../src/core/delivery';
import type { PlayerEvent } from '../../src/core/events';
import { readLighter } from '../../src/core/lighter';
import { STORAGE, several, throughServer, makeVideo, fire, flush, playTo, newFile, fail, saving, of, lastReport, openPlayer } from './attachDeliveryScene';

let player: AttachedPlayer | undefined;
/** What the storage answers to the check: true, false, or never (a promise the test settles). */
let reachable: boolean | Promise<boolean> = true;
const prober = vi.fn((_origin: string) => Promise.resolve(reachable));

const open = (...args: Parameters<typeof openPlayer>) => {
  const opened = openPlayer(...args);
  player = opened.player;
  return opened.h;
};

beforeEach(() => { vi.useFakeTimers(); reachable = true; prober.mockClear(); resetDelivery(prober); });
afterEach(() => { player?.detach(); player = undefined; resetDelivery(); vi.useRealTimers(); });

describe('attachPlayer: a file the storage does not deliver', () => {
  it('a long stop goes to the lighter version from the same point, counts as a stop, and the next video starts there', async () => {
    const events: PlayerEvent[] = []; const h = open(events, {}, several);
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); fire(h, 'play'); playTo(h, 10, 12);
    fire(h, 'waiting');
    await vi.advanceTimersByTimeAsync(WAITING_LIGHTER_MS - 1);
    expect(h.video.src).toBe(several[0].src);
    await vi.advanceTimersByTimeAsync(1);
    expect(h.video.src).toBe(several[1].src);
    expect(player!.delivery()).toBe('storage');
    expect(of(events, 'qualityChange')).toEqual([{ type: 'qualityChange', quality: '480p', automatic: true }]);
    expect(readLighter()).toBe('480p');
    newFile(h); fire(h, 'loadedmetadata');
    expect(h.video.currentTime).toBe(12);
    fire(h, 'seeking'); fire(h, 'seeked'); h.define('paused', false); fire(h, 'playing');
    await player!.requestSave('leave');
    expect(lastReport(events)).toMatchObject({ quality: '480p', qualitySwitches: 1, stallCount: 1, stallMs: WAITING_LIGHTER_MS });
  });

  it('a long stop through the server goes to the lighter version too', async () => {
    holdServer('stall');
    const events: PlayerEvent[] = []; const h = open(events, {}, several, several[0].fallback);
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); playTo(h, 10, 12);
    fire(h, 'waiting');
    await vi.advanceTimersByTimeAsync(WAITING_LIGHTER_MS);
    expect(h.video.src).toBe(`${location.origin}/api/media?quality=480p&via=server`);
  });

  it('a long stop keeps the version the viewer picked, and one that ended or was paused changes nothing', async () => {
    const events: PlayerEvent[] = []; let choice: '720p' | 'auto' = '720p';
    const h = open(events, { preference: () => choice }, several);
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); playTo(h, 10, 12);
    fire(h, 'waiting'); await vi.advanceTimersByTimeAsync(WAITING_LIGHTER_MS + 1000); fire(h, 'playing');
    choice = 'auto';
    fire(h, 'waiting'); await vi.advanceTimersByTimeAsync(WAITING_LIGHTER_MS - 1); h.define('paused', true); fire(h, 'pause');
    await vi.advanceTimersByTimeAsync(WAITING_LIGHTER_MS);
    expect(of(events, 'qualityChange')).toEqual([]);
    expect(readLighter()).toBeNull();
  });

  it('a long stop without any connection keeps the version: a lighter file would not come either', async () => {
    resetDelivery(prober, () => Promise.resolve(false));
    const events: PlayerEvent[] = []; const h = open(events, {}, several);
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); playTo(h, 10, 12);
    await vi.advanceTimersByTimeAsync(PROBE_RECHECK_MS + 1);
    reachable = false;
    fire(h, 'waiting'); await vi.advanceTimersByTimeAsync(WAITING_LIGHTER_MS + 1000);
    expect(of(events, 'qualityChange')).toEqual([]);
  });

  it('a long stop with no storage to ask goes to the server sooner', async () => {
    const preview = [{ src: '/api/videos/1/file', fallback: '/api/videos/1/file?via=server' }];
    const events: PlayerEvent[] = []; const h = open(events, {}, preview);
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); playTo(h, 0, 5);
    fire(h, 'waiting');
    await vi.advanceTimersByTimeAsync(WAITING_UNCHECKED_MS - 1);
    expect(player!.delivery()).toBe('storage');
    await vi.advanceTimersByTimeAsync(1);
    expect(player!.delivery()).toBe('server');
  });

  it('changing the quality after the change keeps asking through the server', async () => {
    const events: PlayerEvent[] = []; const h = open(events, {}, several);
    fire(h, 'loadstart'); fail(h);
    expect(h.video.src).toBe(throughServer);
    newFile(h); fire(h, 'loadedmetadata'); h.video.play(); playTo(h, 0, 3);
    player!.switchQuality('480p');
    expect(h.video.src).toBe(`${location.origin}/api/media?quality=480p&via=server`);
  });

  it('a quality that does not arrive from the storage arrives through the server, at the same point', async () => {
    const events: PlayerEvent[] = []; const h = open(events, {}, several);
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); playTo(h, 10, 12);
    await vi.advanceTimersByTimeAsync(PROBE_RECHECK_MS + 30_000);
    player!.switchQuality('480p');
    expect(h.video.src).toBe(several[1].src);
    reachable = false;
    newFile(h);
    await flush();
    expect(h.video.src).toBe(`${location.origin}/api/media?quality=480p&via=server`);
    newFile(h); fire(h, 'loadedmetadata');
    expect(h.video.currentTime).toBe(12);
  });

  it('goes to the 720p through the server when it was playing the 1080p by itself, in the same change of file', async () => {
    const made = [
      { src: `${STORAGE}/1080.mp4?sig=a`, quality: '1080p' as const, fallback: '/api/media?quality=1080p&via=server' },
      { src: `${STORAGE}/720.mp4?sig=b`, quality: '720p' as const, fallback: '/api/media?via=server' },
    ];
    const assigned: string[] = [];
    const events: PlayerEvent[] = [];
    const h = makeVideo();
    h.video.src = made[0].src;
    const descriptor = Object.getOwnPropertyDescriptor(HTMLMediaElement.prototype, 'src')!;
    Object.defineProperty(h.video, 'src', {
      configurable: true, get() { return descriptor.get!.call(this); },
      set(value: string) { assigned.push(value); descriptor.set!.call(this, value); },
    });
    player = attachPlayer(h.video, { sources: made, quality: '1080p', preference: () => 'auto', onEvent: saving(events) });
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); fire(h, 'play'); playTo(h, 30, 32);
    fail(h);
    // one file asked, not two: the lighter version, through the server
    expect(assigned).toEqual(['/api/media?via=server']);
    expect(of(events, 'qualityChange')).toEqual([{ type: 'qualityChange', quality: '720p', automatic: true }]);
    expect(of(events, 'delivery')).toEqual([{ type: 'delivery', delivery: 'server', reason: 'error' }]);
    newFile(h); fire(h, 'loadedmetadata');
    expect(h.video.currentTime).toBe(32);
    fire(h, 'seeking'); fire(h, 'seeked'); h.define('paused', false); fire(h, 'playing');
    await player!.requestSave('leave');
    expect(lastReport(events)).toMatchObject({ quality: '720p', qualitySwitches: 1, delivery: 'server', fallbackReason: 'error' });
  });

  it('counts the stop that led to the server even when the quality goes down in the same change', async () => {
    const made = [
      { src: `${STORAGE}/1080.mp4?sig=a`, quality: '1080p' as const, fallback: '/api/media?quality=1080p&via=server' },
      { src: `${STORAGE}/720.mp4?sig=b`, quality: '720p' as const, fallback: '/api/media?via=server' },
    ];
    const events: PlayerEvent[] = []; const h = makeVideo();
    h.video.src = made[0].src;
    player = attachPlayer(h.video, { sources: made, quality: '1080p', preference: () => 'auto', onEvent: saving(events) });
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); fire(h, 'play'); playTo(h, 10, 12);
    await vi.advanceTimersByTimeAsync(PROBE_RECHECK_MS + 1);
    reachable = false;
    fire(h, 'waiting');
    await vi.advanceTimersByTimeAsync(WAITING_CHECK_MS);
    expect(h.video.src).toBe(throughServer);
    newFile(h); fire(h, 'loadedmetadata'); fire(h, 'seeking'); fire(h, 'seeked'); h.define('paused', false); fire(h, 'playing');
    await player!.requestSave('leave');
    expect(lastReport(events)).toMatchObject({ quality: '720p', delivery: 'server', fallbackReason: 'stall', stallCount: 1, stallMs: WAITING_CHECK_MS, qualitySwitches: 1 });
  });

  it('keeps the 1080p through the server for the viewer who picked it', async () => {
    const made = [
      { src: `${STORAGE}/1080.mp4?sig=a`, quality: '1080p' as const, fallback: '/api/media?quality=1080p&via=server' },
      { src: `${STORAGE}/720.mp4?sig=b`, quality: '720p' as const, fallback: '/api/media?via=server' },
    ];
    const events: PlayerEvent[] = []; const h = makeVideo();
    h.video.src = made[0].src;
    player = attachPlayer(h.video, { sources: made, quality: '1080p', preference: () => '1080p', onEvent: saving(events) });
    fire(h, 'loadstart'); fail(h);
    expect(h.video.src).toBe(`${location.origin}/api/media?quality=1080p&via=server`);
    expect(of(events, 'qualityChange')).toEqual([]);
  });
});
