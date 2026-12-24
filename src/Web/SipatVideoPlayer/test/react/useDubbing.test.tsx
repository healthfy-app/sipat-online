import { act, cleanup, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { useDubbing } from '../../src/react/useDubbing';

const spanish = { src: '/es.m4a', language: 'es', label: 'Español' };
const tracks = [spanish];
const play = vi.fn<(element: HTMLMediaElement) => void>();
const pause = vi.fn<(element: HTMLMediaElement) => void>();

beforeEach(() => {
  vi.useFakeTimers();
  localStorage.clear();
  play.mockClear();
  pause.mockClear();
  vi.spyOn(HTMLMediaElement.prototype, 'play').mockImplementation(function (this: HTMLMediaElement) { play(this); return Promise.resolve(); });
  vi.spyOn(HTMLMediaElement.prototype, 'pause').mockImplementation(function (this: HTMLMediaElement) { pause(this); });
  vi.spyOn(HTMLMediaElement.prototype, 'load').mockImplementation(() => undefined);
});
afterEach(() => { cleanup(); vi.useRealTimers(); vi.restoreAllMocks(); });

/** A video on screen, playing, with the Spanish sound chosen. */
function dubbedVideo() {
  const video = document.createElement('video');
  Object.defineProperty(video, 'paused', { configurable: true, value: false });
  Object.defineProperty(video, 'readyState', { configurable: true, value: 4 });
  const ref = { current: video };
  const { result } = renderHook(() => useDubbing(ref, tracks));
  act(() => result.current.chooseAudio('es'));
  const track = play.mock.calls[0][0] as HTMLAudioElement;
  return { video, result, track };
}

describe('useDubbing', () => {
  it('goes on dubbed when the browser says the video stopped arriving but the picture goes on', () => {
    const { video, track } = dubbedVideo();
    pause.mockClear();
    act(() => { video.dispatchEvent(new Event('stalled')); });
    expect(pause).not.toHaveBeenCalledWith(track);
    act(() => { video.dispatchEvent(new Event('waiting')); });
    expect(pause).toHaveBeenCalledWith(track);
  });

  it('keeps one sound when the language already playing is chosen again', () => {
    const { result } = dubbedVideo();
    const sounds = new Set(play.mock.calls.map(call => call[0]));
    act(() => result.current.chooseAudio('es'));
    expect(new Set(play.mock.calls.map(call => call[0]))).toEqual(sounds);
    expect(sounds.size).toBe(1);
  });

  it('gives the original sound back when the track fails', () => {
    const { video, result, track } = dubbedVideo();
    expect(video.muted).toBe(true);
    act(() => { track.dispatchEvent(new Event('error')); });
    expect(result.current.dubbed).toBeNull();
    expect(video.muted).toBe(false);
  });

  it('gives the original sound back when the track never comes', () => {
    const { video, result } = dubbedVideo();
    act(() => { vi.advanceTimersByTime(9_999); });
    expect(result.current.dubbed).toBe(spanish);
    act(() => { vi.advanceTimersByTime(1); });
    expect(result.current.dubbed).toBeNull();
    expect(video.muted).toBe(false);
  });
});
