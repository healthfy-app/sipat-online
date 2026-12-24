import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { AttachedPlayer } from '../../src/core/attach';
import { holdServer, readServerHold, resetDelivery } from '../../src/core/delivery';
import type { PlayerEvent } from '../../src/core/events';
import { STORAGE, single, throughServer, fire, playTo, newFile, fail, of, lastReport, openPlayer } from './attachDeliveryScene';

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
  it('a tab that already found the storage out of reach starts through the server, and is not watched there', async () => {
    holdServer('probe');
    const events: PlayerEvent[] = []; const h = open(events, {}, single, single[0].fallback);
    expect(player!.delivery()).toBe('server');
    fire(h, 'loadstart');
    await vi.advanceTimersByTimeAsync(120_000);
    expect(h.video.src).toBe(throughServer);
    expect(prober).not.toHaveBeenCalled();
    fire(h, 'loadedmetadata'); h.video.play(); fire(h, 'play'); playTo(h, 0, 2);
    await player!.requestSave('leave');
    expect(lastReport(events)).toMatchObject({ delivery: 'server', fallbackReason: 'probe' });
  });

  it('when it is the server that fails, the storage gets its turn, and the tab goes back to it', async () => {
    holdServer('timeout');
    const events: PlayerEvent[] = []; const h = open(events, {}, single, single[0].fallback);
    fire(h, 'loadstart'); fail(h);
    expect(h.video.src).toBe(single[0].src);
    expect(of(events, 'error')).toEqual([]);
    expect(of(events, 'delivery')).toEqual([{ type: 'delivery', delivery: 'storage', reason: 'error' }]);
    newFile(h); fire(h, 'loadedmetadata');
    expect(readServerHold()).toBeNull();
    // both ways were tried: the next error is shown
    fail(h);
    expect(of(events, 'error')).toHaveLength(1);
    expect(h.video.src).toBe(single[0].src);
  });

  it('a source with no other way behaves as it always did', async () => {
    const plain = [{ src: `${STORAGE}/720.mp4` }];
    const events: PlayerEvent[] = []; const h = open(events, {}, plain);
    fire(h, 'loadstart'); h.video.play(); fire(h, 'play');
    fire(h, 'waiting'); fire(h, 'stalled');
    await vi.advanceTimersByTimeAsync(120_000);
    expect(h.video.src).toBe(plain[0].src);
    expect(prober).not.toHaveBeenCalled();
    fail(h);
    expect(of(events, 'error')).toEqual([{ type: 'error', kind: 'network' }]);
    expect(of(events, 'delivery')).toEqual([]);
  });

  it('stops watching when detached', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart');
    player!.detach(); player = undefined;
    await vi.advanceTimersByTimeAsync(120_000);
    fail(h);
    expect(h.video.src).toBe(single[0].src);
  });
});
