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
  const now = { time: 0, paused: false, ended: false, seeking: false };
  Object.defineProperties(video, {
    currentTime: { configurable: true, get: () => now.time },
    paused: { configurable: true, get: () => now.paused },
    ended: { configurable: true, get: () => now.ended },
    seeking: { configurable: true, get: () => now.seeking },
  });
  const frame = document.createElement('iframe');
  document.body.append(frame);
  const told = vi.spyOn(frame.contentWindow!, 'postMessage').mockImplementation(() => undefined);
  renderHook(() => useSigning({ current: frame }, { current: video }, {
    avatar: { origin: window.location.origin, page: '/libras/avatar/index.html', own: true },
    signsAt: '/libras/sinais/', cues, known: null, ready: true, ...signing,
  }));
  return {
    /** What the avatar was told to do with `method`, in order. */
    orders: (method: string) => told.mock.calls.map(([message]) => message as { method: string; params: unknown })
      .filter(message => message.method === method).map(message => message.params),
    /** The video plays on for `seconds`, the clock with it. */
    run: (seconds: number) => act(() => {
      for (let step = 0; step < Math.round(seconds * 10); step++) {
        if (!now.paused) now.time += 0.1;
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
