import { afterEach, beforeEach, vi } from 'vitest';
import { act, cleanup, renderHook } from '@testing-library/react';
import type { SignCue } from '../../src/core/signs';
import { useSigning, type Signing } from '../../src/react/useSigning';

// handed 1.23 s before each start: at 8.77, 12.27, 15.27 and 38.77
export const cues: SignCue[] = [
  { start: 10, end: 13, text: 'USAR CAPACETE' },
  { start: 13.5, end: 16, text: 'OLHAR ESCADA' },
  { start: 16.5, end: 20, text: 'PEDIR AJUDA' },
  { start: 40, end: 42, text: 'OBRIGADO' },
];
export const stillLoading = ['True', 'False', 'False', 'True', 'True'];
export const standing = ['False', 'False', 'False', 'False', 'True'];

export function mount(signing: Partial<Signing> = {}) {
  const video = document.createElement('video');
  // `slips`: the video goes on whatever its speed says; `stuck`: it does not go on at all
  const now = { time: 0, duration: NaN, paused: false, ended: false, seeking: false, rate: 1, slips: false, stuck: false };
  Object.defineProperties(video, {
    currentTime: { configurable: true, get: () => now.time },
    duration: { configurable: true, get: () => now.duration },
    paused: { configurable: true, get: () => now.paused },
    ended: { configurable: true, get: () => now.ended },
    seeking: { configurable: true, get: () => now.seeking },
    readyState: { configurable: true, get: () => 4 },
    playbackRate: { configurable: true, get: () => now.rate, set: (rate: number) => { now.rate = rate; } },
  });
  video.pause = vi.fn();
  video.play = vi.fn(() => Promise.resolve());
  const frame = document.createElement('iframe');
  document.body.append(frame);
  const told = vi.spyOn(frame.contentWindow!, 'postMessage').mockImplementation(() => undefined);
  let asked: Signing = {
    avatar: { origin: window.location.origin, page: '/libras/avatar/index.html', own: true },
    signsAt: '/libras/sinais/', cues, known: null, ready: true, coming: false, waits: false, ...signing,
  };
  // the same two references at every render, as a component has them
  const frameRef = { current: frame };
  const videoRef = { current: video };
  const hook = renderHook((props: Signing) => useSigning(frameRef, videoRef, props), { initialProps: asked });
  return {
    video, now,
    /** What the avatar's box is told: whether the video is stopped for the avatar, and whether it can be. */
    box: () => hook.result.current,
    change: (next: Partial<Signing>) => { asked = { ...asked, ...next }; hook.rerender(asked); },
    /** What the avatar was told to do with `method`, in order. */
    orders: (method: string) => told.mock.calls.map(([message]) => message as { method: string; params: unknown })
      .filter(message => message.method === method).map(message => message.params),
    /** The video plays on for `seconds`, the clock with it. */
    run: (seconds: number) => act(() => {
      for (let step = 0; step < Math.round(seconds * 10); step++) {
        if (!now.paused && !now.stuck) now.time += 0.1 * (now.slips ? 1 : now.rate);
        vi.advanceTimersByTime(100);
      }
    }),
    says: (event: string, data: unknown) => act(() => {
      window.dispatchEvent(new MessageEvent('message', { data: { type: 'unity_event', event, data }, source: frame.contentWindow }));
    }),
    pause: (ended = false) => act(() => { now.paused = true; now.ended = ended; video.dispatchEvent(new Event('pause')); }),
    play: () => act(() => { now.paused = false; video.dispatchEvent(new Event('play')); }),
    jump: (time: number) => act(() => {
      now.seeking = true;
      now.time = time;
      video.dispatchEvent(new Event('seeking'));
      now.seeking = false;
      video.dispatchEvent(new Event('seeked'));
    }),
    view: (hidden: boolean) => act(() => {
      Object.defineProperty(document, 'hidden', { configurable: true, get: () => hidden });
      document.dispatchEvent(new Event('visibilitychange'));
    }),
  };
}

/** A fake clock, the signs answered, and a clean page after each test. */
export function prepareSigningTests() {
  beforeEach(() => {
    vi.useFakeTimers();
    vi.stubGlobal('fetch', vi.fn(async () => new Response('sinal')));
  });

  afterEach(() => {
    cleanup();
    vi.useRealTimers();
    vi.unstubAllGlobals();
    window.sessionStorage.clear();
    Reflect.deleteProperty(document, 'hidden');
    document.body.replaceChildren();
  });
}
