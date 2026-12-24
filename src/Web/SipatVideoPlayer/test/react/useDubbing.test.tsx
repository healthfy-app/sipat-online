import { act, cleanup, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { resetDelivery } from '../../src/core/delivery';
import type { PlayerAudioTrack } from '../../src/react/useDubbedAudio';
import { useDubbing } from '../../src/react/useDubbing';

const spanish = { src: '/es.m4a', language: 'es', label: 'Español' };
const relayed = { ...spanish, fallback: '/es.m4a?via=server' };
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
afterEach(() => { cleanup(); resetDelivery(); vi.useRealTimers(); vi.restoreAllMocks(); });

/** A video on screen, playing, with the Spanish sound chosen. */
function dubbedVideo(offered: PlayerAudioTrack = spanish) {
  const video = document.createElement('video');
  Object.defineProperty(video, 'paused', { configurable: true, value: false });
  Object.defineProperty(video, 'readyState', { configurable: true, value: 4 });
  const ref = { current: video };
  const tracks = [offered];
  const { result, unmount } = renderHook(() => useDubbing(ref, tracks));
  act(() => result.current.chooseAudio('es'));
  const track = play.mock.calls[0][0] as HTMLAudioElement;
  return { video, result, track, unmount };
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

  it('starts the track again when the picture goes on without it, but not once the track is over', () => {
    const { video, track } = dubbedVideo();
    Object.defineProperty(track, 'paused', { configurable: true, value: true });
    play.mockClear();
    act(() => { video.dispatchEvent(new Event('timeupdate')); });
    expect(play).toHaveBeenCalledWith(track);
    Object.defineProperty(track, 'duration', { configurable: true, value: 30 });
    video.currentTime = 31;
    play.mockClear();
    act(() => { video.dispatchEvent(new Event('timeupdate')); });
    expect(play).not.toHaveBeenCalled();
  });

  it('asks our server for the track the storage does not bring, and only then gives up', () => {
    const { video, result, track } = dubbedVideo(relayed);
    expect(track).toHaveAttribute('src', '/es.m4a');
    act(() => { track.dispatchEvent(new Event('error')); });
    expect(track).toHaveAttribute('src', '/es.m4a?via=server');
    expect(result.current.dubbed).toBe(relayed);
    expect(video.muted).toBe(true);
    act(() => { vi.advanceTimersByTime(10_000); });
    expect(result.current.dubbed).toBeNull();
    expect(result.current.dubLost).toBe(true);
    expect(video.muted).toBe(false);
  });

  it('gives the original sound back when the track fails', () => {
    const { video, result, track } = dubbedVideo();
    expect(video.muted).toBe(true);
    act(() => { track.dispatchEvent(new Event('error')); });
    expect(result.current.dubbed).toBeNull();
    expect(result.current.dubLost).toBe(true);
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
