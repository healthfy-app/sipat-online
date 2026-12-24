import { vi } from 'vitest';
import { attachPlayer } from '../../src/core/attach';
import type { PlayerEvent } from '../../src/core/events';
import type { VideoSource } from '../../src/core/sources';

// The file comes from the storage; when the viewer's network does not reach it, the same file is asked through our server.

export const STORAGE = 'https://storage.test';
export const single = [{ src: `${STORAGE}/720.mp4?sig=a`, fallback: '/api/media?via=server' }];
export const several = [
  { src: `${STORAGE}/720.mp4?sig=a`, quality: '720p' as const, fallback: '/api/media?via=server' },
  { src: `${STORAGE}/480.mp4?sig=b`, quality: '480p' as const, fallback: '/api/media?quality=480p&via=server' },
];
export const throughServer = `${location.origin}/api/media?via=server`;

export function makeVideo(duration = 60) {
  const video = document.createElement('video');
  const define = (name: string, value: unknown) => Object.defineProperty(video, name, { configurable: true, writable: true, value });
  define('duration', duration); define('currentTime', 0); define('paused', true); define('seeking', false); define('playbackRate', 1);
  video.pause = vi.fn(() => { define('paused', true); });
  video.play = vi.fn(() => { define('paused', false); return Promise.resolve(); });
  return { video, define };
}

export type Harness = ReturnType<typeof makeVideo>;
export const fire = (h: Harness, name: string) => h.video.dispatchEvent(new Event(name));
export const flush = () => vi.advanceTimersByTimeAsync(0);
export function playTo(h: Harness, from: number, to: number) {
  h.define('paused', false); h.define('currentTime', from); fire(h, 'playing');
  for (let s = Math.floor(from) + 1; s <= to; s++) { h.define('currentTime', s); fire(h, 'timeupdate'); }
}
/** What the browser does when the element gets another file: it starts at 0, paused. */
export function newFile(h: Harness) {
  h.define('currentTime', 0); h.define('paused', true);
  fire(h, 'emptied'); fire(h, 'pause'); fire(h, 'timeupdate'); fire(h, 'loadstart');
}
export const fail = (h: Harness, code = 2) => {
  Object.defineProperty(h.video, 'error', { configurable: true, value: { code } });
  fire(h, 'error');
};
export const saving = (events: PlayerEvent[]) => (event: PlayerEvent) => {
  events.push(event);
  return event.type === 'save' ? Promise.resolve(true) : undefined;
};
export const of = <T extends PlayerEvent['type']>(events: PlayerEvent[], type: T) =>
  events.filter((event): event is Extract<PlayerEvent, { type: T }> => event.type === type);
export const lastReport = (events: PlayerEvent[]) => of(events, 'quality').at(-1)?.summary;

/** A video with the player on it, over sources the test gives; its saves always answer. */
export function openPlayer(events: PlayerEvent[], extra: Partial<Parameters<typeof attachPlayer>[1]> = {}, sources: VideoSource[] = single, first: string = sources[0].src) {
  const h = makeVideo();
  h.video.src = first;
  const player = attachPlayer(h.video, {
    sources, quality: sources.length === 1 ? 'single' : '720p', preference: () => 'auto', onEvent: saving(events), ...extra,
  });
  return { h, player };
}
