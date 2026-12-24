import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { AttachedPlayer } from '../../src/core/attach';
import { PROBE_RECHECK_MS, WAITING_CHECK_MS, WAITING_HARD_MS, readServerHold, resetDelivery } from '../../src/core/delivery';
import type { PlayerEvent } from '../../src/core/events';
import { throughServer, fire, flush, playTo, newFile, of, lastReport, openPlayer } from './attachDeliveryScene';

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
  it('a video that stops in the middle goes on from the same point through the server', async () => {
    const events: PlayerEvent[] = []; const h = open(events, { rules: { watchInOrder: true }, furthest: 50 });
    fire(h, 'loadstart'); fire(h, 'loadedmetadata');
    h.video.play(); fire(h, 'play'); playTo(h, 40, 42);
    await vi.advanceTimersByTimeAsync(PROBE_RECHECK_MS + 1);

    reachable = false; // the route to the storage died while the video played
    fire(h, 'waiting');
    await vi.advanceTimersByTimeAsync(WAITING_CHECK_MS);
    expect(h.video.src).toBe(throughServer);
    expect(of(events, 'delivery')).toEqual([{ type: 'delivery', delivery: 'server', reason: 'stall' }]);
    // what was watched up to there is saved before the file changes
    expect(of(events, 'save')).toContainEqual({ type: 'save', reason: 'pause', positionMs: 42_000, range: { startMs: 40_000, endMs: 42_000 } });

    events.length = 0;
    newFile(h);
    fire(h, 'loadedmetadata');
    expect(h.video.currentTime).toBe(42);
    fire(h, 'seeking'); fire(h, 'seeked');
    expect(h.video.play).toHaveBeenCalledTimes(2);
    h.define('paused', false); fire(h, 'playing');
    for (let t = 43; t <= 45; t++) { h.define('currentTime', t); fire(h, 'timeupdate'); }
    // nothing of the change reached the page as a pause
    expect(of(events, 'paused')).toEqual([]);

    await player!.requestSave('leave');
    // the stop that led to the change is the viewer's two seconds; the wait for the other way is not a stall of the video
    expect(lastReport(events)).toMatchObject({ delivery: 'server', fallbackReason: 'stall', stallCount: 1, stallMs: WAITING_CHECK_MS, errorKind: null });
    // the range goes on from where the viewer was, never from 0
    expect(of(events, 'save').at(-1)).toMatchObject({ positionMs: 45_000, range: { startMs: 42_000, endMs: 45_000 } });

    // and the lock of what was not watched yet stays where it was
    h.define('currentTime', 58); fire(h, 'seeking');
    expect(h.video.currentTime).toBe(50);
    expect(of(events, 'seekBlocked')).toHaveLength(1);
  });

  it('a video that got its first bytes and then nothing, before it ever played, is not left waiting', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart');
    h.video.play(); fire(h, 'play'); fire(h, 'waiting'); // the viewer pressed play while the file was being asked
    fire(h, 'loadedmetadata');                           // the start of the file came...
    await vi.advanceTimersByTimeAsync(WAITING_HARD_MS - 1);
    expect(player!.delivery()).toBe('storage');
    await vi.advanceTimersByTimeAsync(1);                // ...and nothing else, with the storage still answering the check
    expect(h.video.src).toBe(throughServer);
    expect(of(events, 'delivery')).toEqual([{ type: 'delivery', delivery: 'server', reason: 'stall' }]);
  });

  it('and goes at once when the storage stops answering right after the first bytes', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart');
    h.video.play(); fire(h, 'play'); fire(h, 'waiting');
    await vi.advanceTimersByTimeAsync(PROBE_RECHECK_MS + 1);
    fire(h, 'loadedmetadata');
    reachable = false;
    await vi.advanceTimersByTimeAsync(WAITING_CHECK_MS);
    expect(h.video.src).toBe(throughServer);
    expect(of(events, 'delivery')).toEqual([{ type: 'delivery', delivery: 'server', reason: 'stall' }]);
  });

  it('a video that starts playing right after its first bytes is left alone', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart');
    h.video.play(); fire(h, 'play'); fire(h, 'waiting');
    fire(h, 'loadedmetadata');
    await vi.advanceTimersByTimeAsync(500);
    playTo(h, 0, 2);
    await vi.advanceTimersByTimeAsync(120_000);
    expect(player!.delivery()).toBe('storage');
    expect(of(events, 'delivery')).toEqual([]);
  });

  it('a viewer without a connection at all is not sent to the server: there is nothing better there', async () => {
    // a tunnel, a lift: neither the storage nor our own server answers
    resetDelivery(prober, () => Promise.resolve(false));
    reachable = false;
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); playTo(h, 20, 22);
    await vi.advanceTimersByTimeAsync(PROBE_RECHECK_MS + 1);
    fire(h, 'stalled');
    await flush();
    // what is already loaded keeps playing; nothing is thrown away to ask a server that is just as far
    expect(player!.delivery()).toBe('storage');
    expect(of(events, 'delivery')).toEqual([]);
    expect(readServerHold()).toBeNull();
  });

  it('a short stop is the connection, not the way', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); playTo(h, 0, 5);
    await flush(); prober.mockClear();
    fire(h, 'waiting');
    await vi.advanceTimersByTimeAsync(WAITING_CHECK_MS - 500);
    fire(h, 'playing');
    await vi.advanceTimersByTimeAsync(120_000);
    expect(prober).not.toHaveBeenCalled();
    expect(player!.delivery()).toBe('storage');
  });

  it('pausing during a stop calls the watch off', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); playTo(h, 0, 5);
    fire(h, 'waiting');
    h.video.pause(); fire(h, 'pause');
    await vi.advanceTimersByTimeAsync(120_000);
    expect(player!.delivery()).toBe('storage');
  });

  it('with the storage answering, a long stop still ends on the server', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); playTo(h, 0, 5);
    fire(h, 'waiting');
    await vi.advanceTimersByTimeAsync(WAITING_HARD_MS - 1);
    expect(player!.delivery()).toBe('storage');
    await vi.advanceTimersByTimeAsync(1);
    expect(h.video.src).toBe(throughServer);
    expect(of(events, 'delivery')).toEqual([{ type: 'delivery', delivery: 'server', reason: 'stall' }]);
  });

  it('the browser noticing that the storage went silent changes the way before the video stops', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); playTo(h, 20, 22);
    await vi.advanceTimersByTimeAsync(PROBE_RECHECK_MS + 1);
    reachable = false;
    fire(h, 'stalled');
    await flush();
    expect(h.video.src).toBe(throughServer);
    expect(of(events, 'delivery')).toEqual([{ type: 'delivery', delivery: 'server', reason: 'stall' }]);
    newFile(h); fire(h, 'loadedmetadata');
    expect(h.video.currentTime).toBe(22);
  });

  it('data arriving again calls the suspicion off', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart'); fire(h, 'loadedmetadata'); h.video.play(); playTo(h, 20, 22);
    await vi.advanceTimersByTimeAsync(PROBE_RECHECK_MS + 1);
    let answer!: (value: boolean) => void;
    reachable = new Promise<boolean>(resolve => { answer = resolve; });
    fire(h, 'stalled');
    fire(h, 'progress');
    answer(false); await flush();
    expect(player!.delivery()).toBe('storage');
  });
});
