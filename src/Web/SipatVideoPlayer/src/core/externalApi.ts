import { vimeo, youTube } from './addresses';
import type { ExternalProvider } from './external';

/** What the page hears from a YouTube or Vimeo player. Times in seconds. */
export interface ProviderCallbacks {
  ready(durationS: number): void;
  play(currentS: number): void;
  pause(currentS: number): void;
  ended(currentS: number): void;
  time(currentS: number): void;
  rate(rate: number): void;
}

/** The commands the page gives the provider's player. */
export interface ProviderControl {
  seek(seconds: number): void;
  pause(): void;
  play(): void;
  setRate(rate: number): void;
  destroy(): void;
}

/** What is used of YouTube's player (IFrame Player API). A player that is still loading may not have its commands yet. */
interface YouTubePlayer {
  getCurrentTime?(): number;
  getDuration?(): number;
  seekTo?(seconds: number, allowSeekAhead: boolean): void;
  pauseVideo?(): void;
  playVideo?(): void;
  setPlaybackRate?(rate: number): void;
}

interface YouTubeEvents {
  onReady(): void;
  onStateChange(event: { data: number }): void;
  onPlaybackRateChange(event: { data: number }): void;
}

interface YouTubeApi {
  Player: new (iframe: HTMLIFrameElement, options: { events: YouTubeEvents }) => YouTubePlayer;
}

/** What Vimeo says with each event followed here. */
interface VimeoEvents {
  timeupdate: { seconds: number };
  play: { seconds: number } | undefined;
  pause: { seconds: number } | undefined;
  ended: { seconds: number } | undefined;
  playbackratechange: { playbackRate: number };
}

type VimeoHandlers = { [Name in keyof VimeoEvents]: (data: VimeoEvents[Name]) => void };

/** What is used of Vimeo's player (Player SDK). */
interface VimeoPlayer {
  ready(): Promise<void>;
  getDuration(): Promise<number>;
  setCurrentTime(seconds: number): Promise<unknown>;
  pause(): Promise<unknown>;
  play(): Promise<unknown>;
  setPlaybackRate(rate: number): Promise<unknown>;
  on<Name extends keyof VimeoEvents>(name: Name, handler: VimeoHandlers[Name]): void;
  off<Name extends keyof VimeoEvents>(name: Name, handler: VimeoHandlers[Name]): void;
}

interface VimeoApi {
  Player: new (iframe: HTMLIFrameElement) => VimeoPlayer;
}

type Win = Window & { YT?: Partial<YouTubeApi>; Vimeo?: Partial<VimeoApi>; onYouTubeIframeAPIReady?: () => void };

const loading = new Map<string, Promise<void>>();

/** A network that drops the request answers nothing at all: past this (ms) the provider's program is not coming. */
const SCRIPT_WAIT_MS = 20_000;

function loadScript(src: string, ready: () => boolean, hook?: (done: () => void) => void): Promise<void> {
  if (ready()) return Promise.resolve();
  const pending = loading.get(src);
  if (pending) return pending;
  const promise = new Promise<void>((resolve, reject) => {
    const script = document.createElement('script');
    const failed = () => { clearTimeout(late); loading.delete(src); script.remove(); reject(new Error(`Could not load ${src}`)); };
    const late = setTimeout(failed, SCRIPT_WAIT_MS);
    const loaded = () => { clearTimeout(late); resolve(); };
    if (hook) hook(loaded);
    script.src = src;
    script.async = true;
    script.onload = () => { if (!hook) loaded(); };
    script.onerror = failed;
    document.head.appendChild(script);
  });
  loading.set(src, promise);
  return promise;
}

function loadYouTube(): Promise<YouTubeApi> {
  const win = window as Win;
  return loadScript(youTube.playerApi, () => !!win.YT?.Player, done => {
    const previous = win.onYouTubeIframeAPIReady;
    win.onYouTubeIframeAPIReady = () => { previous?.(); done(); };
  }).then(() => win.YT as YouTubeApi);
}

function loadVimeo(): Promise<VimeoApi> {
  const win = window as Win;
  return loadScript(vimeo.playerApi, () => !!win.Vimeo?.Player).then(() => win.Vimeo as VimeoApi);
}

const POLL_MS = 400;

const cancelled = () => new Error('The page stopped following this video');

function connectYouTube(iframe: HTMLIFrameElement, on: ProviderCallbacks, signal?: AbortSignal): Promise<ProviderControl> {
  return loadYouTube().then(YT => new Promise<ProviderControl>((resolve, reject) => {
    // only one YT.Player may follow a frame: a second one never hears onReady nor gets getCurrentTime, and the frame
    // keeps talking to the first. A follow given up before the API loaded (React mounts twice in development) makes none
    if (signal?.aborted) { reject(cancelled()); return; }
    let poll: ReturnType<typeof setInterval> | undefined;
    let player: YouTubePlayer | undefined;
    const now = (): number => { try { return Number(player?.getCurrentTime?.()) || 0; } catch { return 0; } };
    const control: ProviderControl = {
      seek: seconds => player?.seekTo?.(seconds, true),
      pause: () => player?.pauseVideo?.(),
      play: () => player?.playVideo?.(),
      setRate: rate => player?.setPlaybackRate?.(rate),
      destroy: () => { clearInterval(poll); },
    };
    player = new YT.Player(iframe, {
      events: {
        onReady: () => {
          // YouTube may report 0 until the video's data arrives: the duration is sent again once known
          let known = Number(player?.getDuration?.()) || 0;
          on.ready(known);
          poll = setInterval(() => {
            const duration = Number(player?.getDuration?.()) || 0;
            if (duration > 0 && duration !== known) { known = duration; on.ready(duration); }
            on.time(now());
          }, POLL_MS);
          resolve(control);
        },
        onStateChange: event => {
          if (event.data === 1) on.play(now());
          else if (event.data === 2) on.pause(now());
          else if (event.data === 0) on.ended(now());
        },
        onPlaybackRateChange: event => on.rate(Number(event.data) || 1),
      },
    });
  }));
}

function connectVimeo(iframe: HTMLIFrameElement, on: ProviderCallbacks, signal?: AbortSignal): Promise<ProviderControl> {
  return loadVimeo().then(async Vimeo => {
    if (signal?.aborted) throw cancelled();
    const player = new Vimeo.Player(iframe);
    let current = 0;
    await player.ready();
    on.ready(Number(await player.getDuration().catch(() => 0)) || 0);
    // Vimeo gives the same player to everyone who follows this frame: each one takes off only its own handlers
    const handlers: VimeoHandlers = {
      timeupdate: data => { current = data.seconds; on.time(current); },
      play: data => { if (data) current = data.seconds; on.play(current); },
      pause: data => { if (data) current = data.seconds; on.pause(current); },
      ended: data => { if (data) current = data.seconds; on.ended(current); },
      playbackratechange: data => on.rate(Number(data.playbackRate) || 1),
    };
    const each = Object.keys(handlers) as (keyof VimeoEvents)[];
    for (const name of each) player.on(name, handlers[name]);
    const ignore = () => undefined;
    return {
      seek: seconds => { player.setCurrentTime(seconds).catch(ignore); },
      pause: () => { player.pause().catch(ignore); },
      play: () => { player.play().catch(ignore); },
      setRate: rate => { player.setPlaybackRate(rate).catch(ignore); },
      destroy: () => { for (const name of each) player.off(name, handlers[name]); },
    };
  });
}

/**
 * Follows the provider iframe through its official player API (the iframe must use `externalEmbedUrl(..., { api: true })`).
 * Once `signal` aborts before the API is loaded, no player is made for the frame and the promise rejects.
 */
export function connectProvider(
  provider: ExternalProvider, iframe: HTMLIFrameElement, on: ProviderCallbacks, signal?: AbortSignal,
): Promise<ProviderControl> {
  return provider === 'YouTube' ? connectYouTube(iframe, on, signal) : connectVimeo(iframe, on, signal);
}
