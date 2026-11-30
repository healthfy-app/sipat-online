import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  HOLD_AFTER_PLAYBACK_MS, HOLD_AFTER_PROBE_MS, PROBE_TIMEOUT_MS, VIA_SERVER_KEY,
  checkStorage, foreignOrigin, holdServer, liftServerHold, probeOrigin, readServerHold, resetDelivery, storageReachable, watchStorage, watchedStorage,
} from '../../src/core/delivery';

const STORAGE = 'https://storage.test';

beforeEach(() => { vi.useFakeTimers(); resetDelivery(); });
afterEach(() => { resetDelivery(); vi.useRealTimers(); });

describe('the hold on the server', () => {
  it('is nothing until something failed', () => {
    expect(readServerHold()).toBeNull();
  });

  it('lasts ten minutes after a failed check and thirty after a failed playback', () => {
    const now = Date.now();
    holdServer('probe', now);
    expect(readServerHold(now)).toEqual({ until: now + HOLD_AFTER_PROBE_MS, reason: 'probe' });
    expect(readServerHold(now + HOLD_AFTER_PROBE_MS - 1)?.reason).toBe('probe');
    expect(readServerHold(now + HOLD_AFTER_PROBE_MS)).toBeNull();

    holdServer('stall', now);
    expect(readServerHold(now)).toEqual({ until: now + HOLD_AFTER_PLAYBACK_MS, reason: 'stall' });
    expect(readServerHold(now + HOLD_AFTER_PLAYBACK_MS)).toBeNull();
  });

  it('is kept for the tab, so the next page of it starts on the way that worked', () => {
    holdServer('timeout');
    expect(JSON.parse(sessionStorage.getItem(VIA_SERVER_KEY)!)).toMatchObject({ reason: 'timeout' });
  });

  it('a failed check does not replace what a failed playback decided', () => {
    const now = Date.now();
    holdServer('error', now);
    holdServer('probe', now + 1000);
    expect(readServerHold(now + 1000)).toEqual({ until: now + HOLD_AFTER_PLAYBACK_MS, reason: 'error' });
  });

  it('a check that passes lifts only the hold a failed check made', () => {
    holdServer('probe');
    liftServerHold(true);
    expect(readServerHold()).toBeNull();

    holdServer('timeout');
    liftServerHold(true);
    expect(readServerHold()?.reason).toBe('timeout');
    liftServerHold();
    expect(readServerHold()).toBeNull();
    expect(sessionStorage.getItem(VIA_SERVER_KEY)).toBeNull();
  });

  it('ignores what it cannot read and still works without a place to keep it', () => {
    sessionStorage.setItem(VIA_SERVER_KEY, 'not json');
    expect(readServerHold()).toBeNull();
    sessionStorage.setItem(VIA_SERVER_KEY, JSON.stringify({ until: 'tomorrow', reason: 'probe' }));
    expect(readServerHold()).toBeNull();
    sessionStorage.setItem(VIA_SERVER_KEY, JSON.stringify({ until: Date.now() + 1000, reason: 'because' }));
    expect(readServerHold()).toBeNull();

    // Safari in private mode: the storage throws
    const broken = {
      getItem: () => { throw new Error('denied'); },
      setItem: () => { throw new Error('denied'); },
      removeItem: () => { throw new Error('denied'); },
    };
    const now = Date.now();
    holdServer('stall', now, broken);
    expect(readServerHold(now, broken)).toEqual({ until: now + HOLD_AFTER_PLAYBACK_MS, reason: 'stall' });
    liftServerHold(false, now, broken);
    expect(readServerHold(now, broken)).toBeNull();
  });
});

describe('foreignOrigin', () => {
  it('names the host of an address that is not the page own', () => {
    expect(foreignOrigin('https://account.r2.cloudflarestorage.com/bucket/videos/1/720p.mp4?X-Amz-Signature=abc')).toBe('https://account.r2.cloudflarestorage.com');
    expect(foreignOrigin('/api/learning/lessons/1/media')).toBeNull();
    expect(foreignOrigin(`${location.origin}/a.mp4`)).toBeNull();
    expect(foreignOrigin('')).toBeNull();
    expect(foreignOrigin(undefined)).toBeNull();
    expect(foreignOrigin('blob:whatever')).toBeNull();
  });
});

describe('probeOrigin', () => {
  it('asks the way the video asks, so the connection is reused, and takes any answer as an open way', async () => {
    const fetcher = vi.fn(() => Promise.resolve({ type: 'opaque', status: 0 }));
    await expect(probeOrigin(STORAGE, { fetcher })).resolves.toBe(true);
    expect(fetcher).toHaveBeenCalledOnce();
    const [address, init] = fetcher.mock.calls[0] as unknown as [string, RequestInit];
    expect(address).toBe(`${STORAGE}/`);
    expect(init).toMatchObject({ mode: 'no-cors', credentials: 'include', cache: 'no-store' });
  });

  it('says no when the request fails', async () => {
    await expect(probeOrigin(STORAGE, { fetcher: () => Promise.reject(new TypeError('Failed to fetch')) })).resolves.toBe(false);
    await expect(probeOrigin(STORAGE, { fetcher: () => { throw new Error('blocked by the page rules'); } })).resolves.toBe(false);
  });

  it('says no when nothing comes back in time, and lets go of the request', async () => {
    let signal: AbortSignal | undefined;
    const answer = probeOrigin(STORAGE, { fetcher: (_address, init) => { signal = init.signal ?? undefined; return new Promise(() => undefined); } });
    let settled: boolean | undefined;
    void answer.then(value => { settled = value; });
    await vi.advanceTimersByTimeAsync(PROBE_TIMEOUT_MS - 1);
    expect(settled).toBeUndefined();
    await vi.advanceTimersByTimeAsync(1);
    expect(settled).toBe(false);
    expect(signal?.aborted).toBe(true);
  });

  it('asks the address it is told to, at the path it is told to', async () => {
    const fetcher = vi.fn(() => Promise.resolve('ok'));
    await probeOrigin('https://app.test', { fetcher, path: '/health' });
    expect((fetcher.mock.calls[0] as unknown as [string])[0]).toBe('https://app.test/health');
  });

  it('an answer that comes in time does not wait for the clock', async () => {
    const answer = probeOrigin(STORAGE, { fetcher: () => new Promise(resolve => setTimeout(() => resolve('ok'), 300)) });
    await vi.advanceTimersByTimeAsync(300);
    await expect(answer).resolves.toBe(true);
    expect(vi.getTimerCount()).toBe(0);
  });
});

describe('checkStorage', () => {
  it('has nothing to ask until a storage is known', () => {
    expect(checkStorage()).toBeNull();
    expect(watchedStorage()).toBeNull();
    expect(storageReachable()).toBeNull();
  });

  it('checks at once when the app says where the files come from, and nothing when they come from our own server', async () => {
    const prober = vi.fn(() => Promise.resolve(true));
    resetDelivery(prober);
    watchStorage(null);
    watchStorage(undefined);
    expect(prober).not.toHaveBeenCalled();

    watchStorage(STORAGE);
    expect(prober).toHaveBeenCalledExactlyOnceWith(STORAGE);
    expect(watchedStorage()).toBe(STORAGE);
    await vi.advanceTimersByTimeAsync(0);
    expect(storageReachable()).toBe(true);
    expect(readServerHold()).toBeNull();
  });

  it('never doubles a check under way and does not repeat a recent one', async () => {
    let answer!: (reachable: boolean) => void;
    const prober = vi.fn(() => new Promise<boolean>(resolve => { answer = resolve; }));
    resetDelivery(prober);
    const first = checkStorage(0, STORAGE);
    const second = checkStorage(0, STORAGE);
    expect(second).toBe(first);
    expect(prober).toHaveBeenCalledOnce();
    answer(true);
    await expect(first).resolves.toBe(true);

    await expect(checkStorage(30_000)).resolves.toBe(true);
    expect(prober).toHaveBeenCalledOnce();
    await vi.advanceTimersByTimeAsync(30_001);
    void checkStorage(30_000);
    expect(prober).toHaveBeenCalledTimes(2);
  });

  it('a storage that does not answer holds the tab on the server, and one that answers again frees it', async () => {
    let reachable = false;
    resetDelivery(() => Promise.resolve(reachable));
    await expect(checkStorage(0, STORAGE)).resolves.toBe(false);
    expect(storageReachable()).toBe(false);
    expect(readServerHold()?.reason).toBe('probe');

    reachable = true;
    await expect(checkStorage(0)).resolves.toBe(true);
    expect(readServerHold()).toBeNull();
  });

  it('with our own server silent too, the viewer has no connection: nothing is decided and nothing is kept', async () => {
    const prober = vi.fn(() => Promise.resolve(false));
    const own = vi.fn(() => Promise.resolve(false));
    resetDelivery(prober, own);
    // "the way is open" here means only "there is nothing to change to"
    await expect(checkStorage(0, STORAGE)).resolves.toBe(true);
    expect(own).toHaveBeenCalledOnce();
    expect(readServerHold()).toBeNull();
    expect(storageReachable()).toBeNull();
    // not remembered: the next call asks again, even one that would accept a recent answer
    await checkStorage(30_000);
    expect(prober).toHaveBeenCalledTimes(2);
  });

  it('a tab already held by a failed check stays held while the viewer is without a connection', async () => {
    let online = true;
    resetDelivery(() => Promise.resolve(false), () => Promise.resolve(online));
    await expect(checkStorage(0, STORAGE)).resolves.toBe(false);
    expect(readServerHold()?.reason).toBe('probe');
    online = false;
    await expect(checkStorage(0)).resolves.toBe(true);
    expect(readServerHold()?.reason).toBe('probe');
  });

  it('our own server is asked only when the storage did not answer', async () => {
    const own = vi.fn(() => Promise.resolve(true));
    resetDelivery(() => Promise.resolve(true), own);
    await expect(checkStorage(0, STORAGE)).resolves.toBe(true);
    expect(own).not.toHaveBeenCalled();
  });

  it('a check of our own server that breaks counts as no connection', async () => {
    resetDelivery(() => Promise.resolve(false), () => Promise.reject(new Error('boom')));
    await expect(checkStorage(0, STORAGE)).resolves.toBe(true);
    expect(readServerHold()).toBeNull();
  });

  it('a storage that answers does not free a tab whose video failed on it', async () => {
    resetDelivery(() => Promise.resolve(true));
    holdServer('timeout');
    await expect(checkStorage(0, STORAGE)).resolves.toBe(true);
    expect(readServerHold()?.reason).toBe('timeout');
  });

  it('a check that breaks counts as no answer', async () => {
    resetDelivery(() => Promise.reject(new Error('boom')));
    await expect(checkStorage(0, STORAGE)).resolves.toBe(false);
    expect(readServerHold()?.reason).toBe('probe');
  });

  it('another storage is checked for itself', async () => {
    const prober = vi.fn(() => Promise.resolve(true));
    resetDelivery(prober);
    await checkStorage(0, STORAGE);
    await checkStorage(30_000, 'https://other.test');
    expect(prober.mock.calls.map(call => (call as unknown as [string])[0])).toEqual([STORAGE, 'https://other.test']);
    expect(watchedStorage()).toBe('https://other.test');
  });
});
