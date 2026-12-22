import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { attachPlayer, type AttachedPlayer } from '../../src/core/attach';
import {
  PROBE_RECHECK_MS, START_HARD_TIMEOUT_MS, START_TIMEOUT_MS, WAITING_CHECK_MS, WAITING_HARD_MS, WAITING_LIGHTER_MS, WAITING_UNCHECKED_MS,
  holdServer, readServerHold, resetDelivery,
} from '../../src/core/delivery';
import type { PlayerEvent } from '../../src/core/events';
import { readLighter } from '../../src/core/lighter';
import type { VideoSource } from '../../src/core/sources';

// The file comes from the storage; when the viewer's network does not reach it, the same file is asked through our server.

const STORAGE = 'https://storage.test';
const single = [{ src: `${STORAGE}/720.mp4?sig=a`, fallback: '/api/media?via=server' }];
const several = [
  { src: `${STORAGE}/720.mp4?sig=a`, quality: '720p' as const, fallback: '/api/media?via=server' },
  { src: `${STORAGE}/480.mp4?sig=b`, quality: '480p' as const, fallback: '/api/media?quality=480p&via=server' },
];
const throughServer = `${location.origin}/api/media?via=server`;

function makeVideo(duration = 60) {
  const video = document.createElement('video');
  const define = (name: string, value: unknown) => Object.defineProperty(video, name, { configurable: true, writable: true, value });
  define('duration', duration); define('currentTime', 0); define('paused', true); define('seeking', false); define('playbackRate', 1);
  video.pause = vi.fn(() => { define('paused', true); });
  video.play = vi.fn(() => { define('paused', false); return Promise.resolve(); });
  return { video, define };
}

type Harness = ReturnType<typeof makeVideo>;
const fire = (h: Harness, name: string) => h.video.dispatchEvent(new Event(name));
const flush = () => vi.advanceTimersByTimeAsync(0);
function playTo(h: Harness, from: number, to: number) {
  h.define('paused', false); h.define('currentTime', from); fire(h, 'playing');
  for (let s = Math.floor(from) + 1; s <= to; s++) { h.define('currentTime', s); fire(h, 'timeupdate'); }
}
/** What the browser does when the element gets another file: it starts at 0, paused. */
function newFile(h: Harness) {
  h.define('currentTime', 0); h.define('paused', true);
  fire(h, 'emptied'); fire(h, 'pause'); fire(h, 'timeupdate'); fire(h, 'loadstart');
}
const fail = (h: Harness, code = 2) => {
  Object.defineProperty(h.video, 'error', { configurable: true, value: { code } });
  fire(h, 'error');
};
const saving = (events: PlayerEvent[]) => (event: PlayerEvent) => {
  events.push(event);
  return event.type === 'save' ? Promise.resolve(true) : undefined;
};
const of = <T extends PlayerEvent['type']>(events: PlayerEvent[], type: T) =>
  events.filter((event): event is Extract<PlayerEvent, { type: T }> => event.type === type);
const lastReport = (events: PlayerEvent[]) => of(events, 'quality').at(-1)?.summary;

let player: AttachedPlayer | undefined;
/** What the storage answers to the check: true, false, or never (a promise the test settles). */
let reachable: boolean | Promise<boolean> = true;
const prober = vi.fn((_origin: string) => Promise.resolve(reachable));

function open(events: PlayerEvent[], extra: Partial<Parameters<typeof attachPlayer>[1]> = {}, sources: VideoSource[] = single, first: string = sources[0].src) {
  const h = makeVideo();
  h.video.src = first;
  player = attachPlayer(h.video, {
    sources, quality: sources.length === 1 ? 'single' : '720p', preference: () => 'auto', onEvent: saving(events), ...extra,
  });
  return h;
}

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
