import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { act, cleanup, renderHook } from '@testing-library/react';
import { signPace, type SignCue } from '../../src/core/signs';
import { useSigning, type Signing } from '../../src/react/useSigning';

// handed 1.23 s before each start: at 8.77, 12.27, 15.27 and 38.77
const cues: SignCue[] = [
  { start: 10, end: 13, text: 'USAR CAPACETE' },
  { start: 13.5, end: 16, text: 'OLHAR ESCADA' },
  { start: 16.5, end: 20, text: 'PEDIR AJUDA' },
  { start: 40, end: 42, text: 'OBRIGADO' },
];
const stillLoading = ['True', 'False', 'False', 'True', 'True'];
const standing = ['False', 'False', 'False', 'False', 'True'];

function mount(signing: Partial<Signing> = {}) {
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

describe('the avatar signing a video', () => {
  it('hands each sentence a little before it is spoken', () => {
    const { orders, run } = mount();
    run(8.6);
    expect(orders('playNow')).toEqual([]);
    run(0.4);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
  });

  it('signs at one speed from beginning to end', () => {
    const { orders, run, says } = mount();
    // each sentence is finished three seconds after it was handed, in time for the next
    for (let sentence = 0; sentence < 3; sentence++) {
      run(sentence === 0 ? 12 : 3);
      says('counter_gloss', [2, 2]);
    }
    run(25);
    expect(orders('playNow')).toEqual(cues.map(cue => cue.text));
    expect(orders('setSlider')).toEqual([signPace]);
  });

  it('finishes a sentence before taking another, and leaves out the one it has no time for', () => {
    const { orders, run, says } = mount();
    run(9);
    run(6.5);
    // the second sentence has been spoken for two seconds, and the avatar is still on the first
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    says('counter_gloss', [1, 2]);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    says('counter_gloss', [2, 2]);
    says('on_playing_state_change', standing);
    // too late for the second one: the avatar goes to the third, whose time is now
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'PEDIR AJUDA']);
    expect(orders('stopAll')).toEqual([]);
  });

  it('does not take what the avatar says as it starts a sentence for the end of it', () => {
    const { orders, run, says } = mount();
    run(9);
    says('counter_gloss', [0, 0]);
    says('on_playing_state_change', standing);
    says('on_playing_state_change', stillLoading);
    run(5);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
  });

  it('stops and goes with the video, and finishes the last sentence when the video ends', () => {
    const { orders, pause, play, run } = mount();
    run(9);
    pause();
    expect(orders('setPauseState')).toEqual([1]);
    run(60);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    play();
    expect(orders('setPauseState')).toEqual([1, 0]);
    pause(true);
    expect(orders('setPauseState')).toEqual([1, 0]);
  });

  it('drops the sentence when the participant jumps, and takes the one of the new place', () => {
    const { jump, orders, run } = mount();
    run(9);
    jump(39);
    expect(orders('stopAll')).toHaveLength(1);
    run(0.1);
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'OBRIGADO']);
  });

  it('does not wait forever for an avatar that stopped answering', () => {
    const { orders, run } = mount();
    run(9);
    // twenty seconds without a sign finished: the sentences of that time were lost, the next one goes
    run(19);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    run(11);
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'OBRIGADO']);
  });

  it('hands nothing while the page is out of view, and drops what the video left behind', () => {
    const { orders, run, view } = mount();
    run(9);
    view(true);
    run(30);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    view(false);
    expect(orders('stopAll')).toHaveLength(1);
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'OBRIGADO']);
  });

  it('fetches ahead the signs that exist, and none for a word the avatar will spell', async () => {
    vi.useRealTimers();
    mount({ known: new Set(['USAR', 'CAPACETE', 'OLHAR', 'PEDIR', 'AJUDA', 'OBRIGADO']), ready: false });
    await vi.waitFor(() => expect(fetch).toHaveBeenCalledTimes(6));
    expect(vi.mocked(fetch).mock.calls.map(([url]) => url)).toEqual(
      ['USAR', 'CAPACETE', 'OLHAR', 'PEDIR', 'AJUDA', 'OBRIGADO'].map(name => `/libras/sinais/${name}`));
  });
});

describe('the video waiting for the avatar', () => {
  /** The avatar finishes the sentence it has. */
  const finishes = (says: ReturnType<typeof mount>['says']) => says('counter_gloss', [2, 2]);

  it('stops as a sentence ends until the avatar has finished it, and goes on as the avatar begins the next', () => {
    const { box, now, orders, run, says } = mount({ waits: true });
    run(12.7);
    expect(now.rate).toBe(1);
    run(3);
    // the first sentence ends at 13: the video stood there, inside it, and the second was not handed
    expect(now.rate).toBe(0);
    expect(now.time).toBeGreaterThan(12.85);
    expect(now.time).toBeLessThan(13.05);
    expect(box().waiting).toBe(true);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    finishes(says);
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'OLHAR ESCADA']);
    // the second is spoken half a second from here and the avatar takes 1.23 s to begin: the video stays 0.7 s more
    run(0.5);
    expect(now.rate).toBe(0);
    run(0.4);
    expect(now.rate).toBe(1);
    expect(box().waiting).toBe(false);
  });

  it('signs every sentence, in order, however long the avatar takes', () => {
    const { orders, run, says } = mount({ waits: true });
    for (let sentence = 0; sentence < cues.length; sentence++) {
      run(30);
      finishes(says);
    }
    run(5);
    expect(orders('playNow')).toEqual(cues.map(cue => cue.text));
    expect(orders('stopAll')).toEqual([]);
  });

  it('does not stop when the avatar is free in time', () => {
    const { now, orders, run, says } = mount({ waits: true });
    run(9.5);
    finishes(says);
    run(3);
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'OLHAR ESCADA']);
    expect(now.time).toBeCloseTo(12.5);
  });

  it('waits for the avatar to come up, and no longer once it is given up on', () => {
    const { change, now, orders, run } = mount({ waits: true, ready: false, coming: true });
    run(12);
    // the first sentence is spoken at 10 and the avatar takes 1.23 s to begin
    expect(now.rate).toBe(0);
    expect(now.time).toBeCloseTo(8.8, 1);
    expect(orders('playNow')).toEqual([]);
    change({ coming: false });
    expect(now.rate).toBe(1);
    run(1);
    expect(now.time).toBeCloseTo(9.8, 1);
  });

  it('hands the first sentence as soon as the avatar is up', () => {
    const { change, now, orders, run } = mount({ waits: true, ready: false, coming: true });
    run(12);
    change({ ready: true, coming: false });
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    run(0.3);
    expect(now.rate).toBe(1);
  });

  it('waits while it is not known yet what is said when', () => {
    const { change, now, run } = mount({ waits: true, ready: false, coming: true, cues: null });
    run(2);
    expect(now.rate).toBe(0);
    expect(now.time).toBe(0);
    change({ cues });
    run(2);
    expect(now.rate).toBe(1);
  });

  it('lets the video go by itself out of view', () => {
    const { now, run, view } = mount({ waits: true });
    run(15);
    expect(now.rate).toBe(0);
    view(true);
    expect(now.rate).toBe(1);
    run(3);
    expect(now.time).toBeGreaterThan(15.5);
  });

  it('lets the video go on a jump', () => {
    const { jump, now, orders, run } = mount({ waits: true });
    run(15);
    expect(now.rate).toBe(0);
    jump(30);
    expect(now.rate).toBe(1);
    expect(orders('stopAll')).toEqual([undefined]);
  });

  it('lets the video go when the participant says not to wait, without starting the sentence again', () => {
    const { change, now, orders, run } = mount({ waits: true });
    run(15);
    expect(now.rate).toBe(0);
    change({ waits: false });
    run(0.2);
    expect(now.rate).toBe(1);
    expect(orders('playNow')).toEqual(['USAR CAPACETE']);
    expect(orders('stopAll')).toEqual([]);
    expect(orders('setSlider')).toEqual([signPace]);
  });

  it('leaves the video at its speed when the box goes away', () => {
    const { now, run } = mount({ waits: true });
    run(15);
    expect(now.rate).toBe(0);
    cleanup();
    expect(now.rate).toBe(1);
  });

  it('does not end with the avatar in the middle of the last sentence', () => {
    const { now, orders, run, says } = mount({ waits: true });
    // the last sentence is spoken up to the end of the video
    now.duration = 42;
    for (let sentence = 0; sentence < cues.length - 1; sentence++) {
      run(18);
      finishes(says);
    }
    while (now.time < 40) run(1);
    run(5);
    // it was handed at 38.77 and is not finished: the video stood before its end
    expect(orders('playNow')).toEqual(cues.map(cue => cue.text));
    expect(now.rate).toBe(0);
    expect(now.time).toBeGreaterThan(41.5);
    expect(now.time).toBeLessThan(41.75);
    finishes(says);
    expect(now.rate).toBe(1);
  });

  it('ends by itself when the avatar finished the last sentence in time', () => {
    const { now, run, says } = mount({ waits: true });
    now.duration = 43;
    for (let sentence = 0; sentence < cues.length - 1; sentence++) {
      run(18);
      finishes(says);
    }
    while (now.time < 40) run(1);
    finishes(says);
    run(4);
    expect(now.rate).toBe(1);
    expect(now.time).toBeGreaterThan(43);
  });

  it('does not wait forever for sentences that never come', () => {
    const { now, run } = mount({ waits: true, cues: null });
    run(7);
    expect(now.rate).toBe(0);
    run(2);
    expect(now.rate).toBe(1);
    expect(now.time).toBeGreaterThan(0.5);
  });

  it('stays stopped while the video is paused, and goes on waiting after', () => {
    const { now, pause, play, run, says } = mount({ waits: true });
    run(15);
    pause();
    run(5);
    expect(now.rate).toBe(0);
    play();
    finishes(says);
    run(1.5);
    expect(now.rate).toBe(1);
  });
});

describe('a browser that does not stop the video as asked', () => {
  it('is not asked again when it refuses the speed', () => {
    const { box, now, orders, run, says, video } = mount({ waits: true });
    Object.defineProperty(video, 'playbackRate', { configurable: true, get: () => now.rate, set: (rate: number) => { now.rate = Math.max(rate, 0.25); } });
    run(15);
    expect(box().canWait).toBe(false);
    expect(box().waiting).toBe(false);
    // the avatar goes on with what it has time for
    says('counter_gloss', [2, 2]);
    run(5);
    expect(orders('playNow')).toEqual(['USAR CAPACETE', 'OLHAR ESCADA']);
    // and the next video does not try
    expect(mount({ waits: true }).box().canWait).toBe(false);
  });

  it('is not asked again when the video goes on at speed 0', () => {
    const { box, now, run } = mount({ waits: true });
    now.slips = true;
    run(15);
    expect(box().canWait).toBe(false);
    expect(now.rate).toBe(1);
  });

  it('is started again by hand when the video does not go on after the wait', () => {
    const { box, now, run, says, video } = mount({ waits: true });
    run(15);
    // from here on the video does not move, whatever its speed says
    now.stuck = true;
    says('counter_gloss', [2, 2]);
    run(1);
    expect(now.rate).toBe(1);
    run(2.5);
    expect(video.pause).toHaveBeenCalledTimes(1);
    expect(video.play).toHaveBeenCalledTimes(1);
    expect(box().canWait).toBe(false);
  });

  it('is not taken for one when the participant pauses as the wait ends', () => {
    const { box, pause, play, run, says, video } = mount({ waits: true });
    run(15);
    says('counter_gloss', [2, 2]);
    run(0.8);
    // let go at this very moment, and paused before it moved
    pause();
    run(5);
    play();
    run(1);
    expect(video.pause).not.toHaveBeenCalled();
    expect(box().canWait).toBe(true);
  });

  it('is left alone when the video goes on as it should', () => {
    const { box, run, says, video } = mount({ waits: true });
    run(15);
    says('counter_gloss', [2, 2]);
    run(4);
    expect(video.pause).not.toHaveBeenCalled();
    expect(box().canWait).toBe(true);
  });
});
