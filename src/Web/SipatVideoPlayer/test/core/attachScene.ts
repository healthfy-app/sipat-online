import { vi } from 'vitest';
import type { PlayerEvent } from '../../src/core/events';

export function makeVideo(duration = 60) {
  const video = document.createElement('video');
  const define = (name: string, value: unknown) => Object.defineProperty(video, name, { configurable: true, writable: true, value });
  define('duration', duration); define('currentTime', 0); define('paused', true); define('seeking', false); define('playbackRate', 1);
  video.pause = vi.fn(() => { define('paused', true); });
  video.play = vi.fn(() => { define('paused', false); return Promise.resolve(); });
  return { video, define };
}

export type Harness = ReturnType<typeof makeVideo>;
export const flush = () => vi.advanceTimersByTimeAsync(0);
export function playTo(h: Harness, from: number, to: number) {
  h.define('paused', false); h.define('currentTime', from); h.video.dispatchEvent(new Event('playing'));
  for (let s = Math.floor(from) + 1; s <= to; s++) { h.define('currentTime', s); h.video.dispatchEvent(new Event('timeupdate')); }
}
export const pauseAt = (h: Harness, at: number) => { h.define('currentTime', at); h.define('paused', true); h.video.dispatchEvent(new Event('pause')); };
export const saving = (events: PlayerEvent[], answer: boolean) => (event: PlayerEvent) => {
  events.push(event);
  return event.type === 'save' ? Promise.resolve(answer) : undefined;
};
