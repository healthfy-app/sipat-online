import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { AttachedPlayer } from '../../src/core/attach';
import { START_HARD_TIMEOUT_MS, START_TIMEOUT_MS, readServerHold, resetDelivery } from '../../src/core/delivery';
import type { PlayerEvent } from '../../src/core/events';
import { STORAGE, single, throughServer, fire, flush, playTo, newFile, fail, of, lastReport, openPlayer } from './attachDeliveryScene';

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
  it('plays from the storage and says so, when nothing is wrong', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart'); await flush();
    expect(prober).toHaveBeenCalledExactlyOnceWith(STORAGE);
    fire(h, 'loadedmetadata'); fire(h, 'play'); playTo(h, 0, 3);
    await vi.advanceTimersByTimeAsync(120_000);
    expect(h.video.src).toBe(single[0].src);
    expect(player!.delivery()).toBe('storage');
    expect(of(events, 'delivery')).toEqual([]);
    expect(readServerHold()).toBeNull();
    await player!.requestSave('leave');
    expect(lastReport(events)).toMatchObject({ delivery: 'storage', fallbackReason: null, errorKind: null });
  });

  it('an error from the storage asks the same file through the server, and nobody hears of the error', async () => {
    const events: PlayerEvent[] = []; const h = open(events, { resumeAt: 12 });
    const heard = vi.fn(); h.video.addEventListener('error', heard);
    fire(h, 'loadstart');
    h.video.play(); fire(h, 'play'); // the viewer pressed play and nothing came
    fail(h);

    expect(h.video.src).toBe(throughServer);
    expect(player!.delivery()).toBe('server');
    expect(heard).not.toHaveBeenCalled();
    expect(of(events, 'error')).toEqual([]);
    expect(of(events, 'delivery')).toEqual([{ type: 'delivery', delivery: 'server', reason: 'error' }]);

    // the file arrives by the other way: it starts where the lesson was left, and plays
    newFile(h);
    expect(of(events, 'paused')).toEqual([]);
    fire(h, 'loadedmetadata');
    expect(h.video.currentTime).toBe(12);
    fire(h, 'seeking'); fire(h, 'seeked');
    expect(h.video.play).toHaveBeenCalledTimes(2);
    fire(h, 'playing');
    await flush();

    // the storage answers the check and still did not deliver: the tab leaves it alone for a good while
    expect(readServerHold()?.reason).toBe('error');
    await player!.requestSave('leave');
    expect(lastReport(events)).toMatchObject({ delivery: 'server', fallbackReason: 'error', errorKind: null, neverStarted: false });
  });

  it('a video that was not asked to play does not start playing because the way changed', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart'); fail(h);
    expect(h.video.src).toBe(throughServer);
    newFile(h); fire(h, 'loadedmetadata');
    expect(h.video.play).not.toHaveBeenCalled();
    // and no playback was opened in the report: nobody asked to play
    expect(of(events, 'quality')).toEqual([]);
  });

  it('when the server fails too, the error is the video and it is shown', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart'); fail(h);
    newFile(h); fail(h);
    expect(of(events, 'error')).toEqual([{ type: 'error', kind: 'network' }]);
    expect(h.video.src).toBe(throughServer);
    // nothing arrived by the server: the tab is not sent there for the next videos
    await flush();
    expect(readServerHold()).toBeNull();
    fail(h, 3);
    expect(of(events, 'error')).toHaveLength(2);
    expect(of(events, 'delivery')).toHaveLength(1);
  });

  it('a file that does not start goes through the server as soon as the storage does not answer', async () => {
    reachable = false;
    const events: PlayerEvent[] = []; const h = open(events);
    h.video.play(); fire(h, 'play');
    fire(h, 'loadstart');
    await flush();
    expect(h.video.src).toBe(throughServer);
    expect(of(events, 'delivery')).toEqual([{ type: 'delivery', delivery: 'server', reason: 'timeout' }]);
    newFile(h); fire(h, 'loadedmetadata'); await flush();
    expect(h.video.play).toHaveBeenCalledTimes(2);
    // it is the check that holds the tab: once the storage answers again, the videos go back to it
    expect(readServerHold()?.reason).toBe('probe');
  });

  it('waits for a check that is slow to answer, and changes the way the moment it says no', async () => {
    let answer!: (value: boolean) => void;
    reachable = new Promise<boolean>(resolve => { answer = resolve; });
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart');
    await vi.advanceTimersByTimeAsync(3000);
    expect(player!.delivery()).toBe('storage');
    answer(false); await flush();
    expect(h.video.src).toBe(throughServer);
  });

  it('with the storage answering, a slow start is given its time, and then goes through the server anyway', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart');
    await vi.advanceTimersByTimeAsync(START_TIMEOUT_MS);
    // eight seconds and nothing: the storage is asked again, now
    expect(prober).toHaveBeenCalledTimes(2);
    expect(player!.delivery()).toBe('storage');
    await vi.advanceTimersByTimeAsync(START_HARD_TIMEOUT_MS - START_TIMEOUT_MS - 1);
    expect(player!.delivery()).toBe('storage');
    await vi.advanceTimersByTimeAsync(1);
    expect(h.video.src).toBe(throughServer);
    expect(of(events, 'delivery')).toEqual([{ type: 'delivery', delivery: 'server', reason: 'timeout' }]);
    newFile(h); fire(h, 'loadedmetadata'); await flush();
    expect(readServerHold()?.reason).toBe('timeout');
  });

  it('a file that arrives in time stays on the storage', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart');
    await vi.advanceTimersByTimeAsync(START_TIMEOUT_MS - 1000);
    fire(h, 'loadedmetadata');
    await vi.advanceTimersByTimeAsync(120_000);
    expect(h.video.src).toBe(single[0].src);
    expect(of(events, 'delivery')).toEqual([]);
  });

  it('with no storage to ask, eight seconds without the file are answer enough', async () => {
    // the operation's preview: the address is our own, and it is the server that sends the browser to the storage
    const preview = [{ src: '/api/videos/1/file', fallback: '/api/videos/1/file?via=server' }];
    const events: PlayerEvent[] = []; const h = open(events, {}, preview);
    fire(h, 'loadstart');
    await vi.advanceTimersByTimeAsync(START_TIMEOUT_MS - 1);
    expect(player!.delivery()).toBe('storage');
    await vi.advanceTimersByTimeAsync(1);
    expect(h.video.src).toBe(`${location.origin}/api/videos/1/file?via=server`);
    expect(prober).not.toHaveBeenCalled();
    newFile(h); fire(h, 'loadedmetadata'); await flush();
    expect(readServerHold()?.reason).toBe('timeout');
  });

  it('a browser that chose not to load yet is not a storage that failed', async () => {
    const events: PlayerEvent[] = []; const h = open(events);
    fire(h, 'loadstart'); fire(h, 'suspend'); // no preload, or a phone saving data
    await vi.advanceTimersByTimeAsync(120_000);
    expect(player!.delivery()).toBe('storage');
    // the viewer plays: now the file has its time to show something
    h.video.play(); fire(h, 'play');
    await vi.advanceTimersByTimeAsync(START_HARD_TIMEOUT_MS);
    expect(h.video.src).toBe(throughServer);
  });

  it('a page nobody is looking at is watched from the moment it is seen again', async () => {
    const visibility = (state: string) => {
      Object.defineProperty(document, 'visibilityState', { configurable: true, value: state });
      document.dispatchEvent(new Event('visibilitychange'));
    };
    try {
      const events: PlayerEvent[] = []; const h = open(events);
      visibility('hidden');
      fire(h, 'loadstart');
      await vi.advanceTimersByTimeAsync(120_000);
      expect(player!.delivery()).toBe('storage');
      visibility('visible');
      await vi.advanceTimersByTimeAsync(START_HARD_TIMEOUT_MS - 1);
      expect(player!.delivery()).toBe('storage');
      await vi.advanceTimersByTimeAsync(1);
      expect(h.video.src).toBe(throughServer);
    } finally {
      Object.defineProperty(document, 'visibilityState', { configurable: true, value: 'visible' });
    }
  });
});
