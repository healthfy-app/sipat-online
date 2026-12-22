// What this tab learned about how much the viewer's connection carries. Pure TypeScript.
//
// People watch one video after the other. When one had to step down to play without stopping, the next would
// start at the top again and stop again: for a while "Automática" starts where the last one ended.

import { WAITING_LIGHTER_MS, hasConnection } from './delivery';
import { readPlaybackEnvironment } from './quality';
import { QUALITY_ORDER, type SourceQuality } from './sources';

/** sessionStorage: the version the player stepped down to, and until when the next videos start there. */
export const LIGHTER_KEY = 'sipat-player-lighter';
/** A connection gets better too: after this the best version is tried again. */
export const LIGHTER_MS = 15 * 60_000;

interface Lighter { quality: SourceQuality; until: number }
type TabStorage = Pick<Storage, 'getItem' | 'setItem' | 'removeItem'>;

// What the tab knows when sessionStorage is not there (Safari private mode): it lasts the page.
let remembered: Lighter | null = null;

function parse(raw: string | null): Lighter | null {
  if (!raw) return null;
  try {
    const value = JSON.parse(raw) as Partial<Lighter> | null;
    return value && typeof value.until === 'number' && QUALITY_ORDER.includes(value.quality as SourceQuality)
      ? { quality: value.quality as SourceQuality, until: value.until }
      : null;
  } catch {
    return null;
  }
}

export function rememberLighter(quality: SourceQuality, now: number = Date.now(), storage?: TabStorage): void {
  remembered = { quality, until: now + LIGHTER_MS };
  try { (storage ?? sessionStorage).setItem(LIGHTER_KEY, JSON.stringify(remembered)); } catch { /* it lasts the page */ }
}

/** The best version the next video should start at, or null when nothing was learned (or it was long ago). */
export function readLighter(now: number = Date.now(), storage?: TabStorage): SourceQuality | null {
  let lighter = remembered;
  try { lighter = parse((storage ?? sessionStorage).getItem(LIGHTER_KEY)) ?? lighter; } catch { /* the page's own memory answers */ }
  return lighter && lighter.until > now ? lighter.quality : null;
}

/**
 * The best version "Automática" starts at: what the tab learned, or the 720p on a phone. On a screen that small
 * the 1080p is twice the data for a difference that hardly shows; who wants it picks it in the menu.
 */
export function automaticCeiling(): SourceQuality | null {
  return readLighter() ?? (readPlaybackEnvironment().device === 'phone' ? '720p' : null);
}

export interface LongWait {
  /** The video stopped: its time starts now. */
  watch(): void;
  stop(): void;
}

/**
 * One long wait asks for one version down, without waiting for the video to come back first. `lighter` is the
 * version to go to while the video is still stopped, or null. A viewer without any connection is left waiting:
 * another file would not come either.
 */
export function createLongWait(options: { origin: () => string | null; lighter: () => SourceQuality | null; stepDown: (to: SourceQuality) => void }): LongWait {
  let timer: ReturnType<typeof setTimeout> | undefined;
  const stop = () => clearTimeout(timer);
  return {
    stop,
    watch() {
      stop();
      timer = setTimeout(() => {
        const wanted = options.lighter();
        if (!wanted) return;
        void hasConnection(options.origin()).then(connected => {
          if (connected && options.lighter() === wanted) options.stepDown(wanted);
        });
      }, WAITING_LIGHTER_MS);
    },
  };
}

/** For the tests. */
export function resetLighter(): void {
  remembered = null;
  try { sessionStorage.removeItem(LIGHTER_KEY); } catch { /* nothing kept */ }
}
