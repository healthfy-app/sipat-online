// Which way a video's file comes. Pure TypeScript.
//
// The usual way is straight from the storage: it is fast and costs our server nothing. Some networks do not
// reach the storage, though (a provider that drops the route to it, a company firewall that only lets the
// platform's own address through): every screen opens and only the video stays loading forever. For those
// the same file comes through our own server (the source's `fallback` address).
//
// To make the change something nobody notices, the storage is checked before any video is opened (a request
// of a few bytes that, when the way is open, also leaves the connection ready for the video), and what was
// found is remembered for the tab: the next videos start on the way that works.

export type Delivery = 'storage' | 'server';

/**
 * Why a playback went through the server: the check found the storage out of reach before anything was
 * played ('probe'), the file gave an error ('error'), it did not start ('timeout') or it stopped in the
 * middle ('stall').
 */
export type FallbackReason = 'probe' | 'error' | 'timeout' | 'stall';

/** sessionStorage: until when the videos of this tab start through the server, and why. */
export const VIA_SERVER_KEY = 'sipat-player-via-server';
/** No answer from the storage within this time means the network does not reach it. */
export const PROBE_TIMEOUT_MS = 4000;
/** A check this recent is not repeated when a video starts. */
export const PROBE_FRESH_MS = 30_000;
/** While a video is in trouble, a check older than this is made again. */
export const PROBE_RECHECK_MS = 5000;
/** A file asked from the storage that shows nothing after this long has the storage asked again; with no storage to ask, it goes to the server. */
export const START_TIMEOUT_MS = 8000;
/** ...and by this time it goes through the server whatever the check says: answering a small request is not delivering a video. */
export const START_HARD_TIMEOUT_MS = 20_000;
/** A video stopped in the middle for this long has the storage asked. */
export const WAITING_CHECK_MS = 2000;
/** Stopped for this long, the connection does not carry this version: one version down (see attach.ts). */
export const WAITING_LIGHTER_MS = 5000;
/** Stopped for this long with no storage to ask: through the server. */
export const WAITING_UNCHECKED_MS = 8000;
/** Stopped for this long even with the storage answering: through the server. */
export const WAITING_HARD_MS = 20_000;
/** A failed check keeps the tab on the server for this long; the next check that passes lifts it. */
export const HOLD_AFTER_PROBE_MS = 10 * 60_000;
/** A file that failed while playing keeps the tab on the server for this long, whatever the checks say. */
export const HOLD_AFTER_PLAYBACK_MS = 30 * 60_000;

export interface ServerHold { until: number; reason: FallbackReason }

const REASONS: readonly FallbackReason[] = ['probe', 'error', 'timeout', 'stall'];

type HoldStorage = Pick<Storage, 'getItem' | 'setItem' | 'removeItem'>;

// What the tab knows when sessionStorage is not there (Safari private mode): it lasts the page.
let rememberedHold: ServerHold | null = null;

function tabStorage(storage?: HoldStorage): HoldStorage | null {
  try { return storage ?? sessionStorage; } catch { return null; }
}

function parseHold(raw: string | null): ServerHold | null {
  if (!raw) return null;
  try {
    const value = JSON.parse(raw) as Partial<ServerHold> | null;
    return value && typeof value.until === 'number' && Number.isFinite(value.until) && REASONS.includes(value.reason as FallbackReason)
      ? { until: value.until, reason: value.reason as FallbackReason }
      : null;
  } catch {
    return null;
  }
}

/** The hold in force, or null: with one, the videos of this tab start through the server. */
export function readServerHold(now: number = Date.now(), storage?: HoldStorage): ServerHold | null {
  let hold = rememberedHold;
  try { hold = parseHold(tabStorage(storage)?.getItem(VIA_SERVER_KEY) ?? null) ?? hold; } catch { /* the page's own memory answers */ }
  return hold && hold.until > now ? hold : null;
}

/** The storage did not answer (`'probe'`) or a file from it failed: the next videos of this tab start through the server. */
export function holdServer(reason: FallbackReason, now: number = Date.now(), storage?: HoldStorage): void {
  const current = readServerHold(now, storage);
  // a failed check does not replace what a failed playback decided, which lasts longer and no check lifts
  if (reason === 'probe' && current && current.reason !== 'probe') return;
  const hold: ServerHold = { until: now + (reason === 'probe' ? HOLD_AFTER_PROBE_MS : HOLD_AFTER_PLAYBACK_MS), reason };
  rememberedHold = hold;
  try { tabStorage(storage)?.setItem(VIA_SERVER_KEY, JSON.stringify(hold)); } catch { /* it lasts the page */ }
}

/**
 * The videos go back to starting from the storage. With `onlyProbe` (the check reached the storage) a hold
 * that a failed playback made stays its time: answering a small request is not the same as delivering a video.
 */
export function liftServerHold(onlyProbe = false, now: number = Date.now(), storage?: HoldStorage): void {
  const current = readServerHold(now, storage);
  if (onlyProbe && current && current.reason !== 'probe') return;
  rememberedHold = null;
  try { tabStorage(storage)?.removeItem(VIA_SERVER_KEY); } catch { /* nothing kept */ }
}

/** The origin of an address on another host (the storage); null for an address of the page's own host. */
export function foreignOrigin(address: string | null | undefined): string | null {
  if (!address) return null;
  try {
    const url = new URL(address, location.href);
    return url.origin !== 'null' && url.origin !== location.origin ? url.origin : null;
  } catch {
    return null;
  }
}

type Fetcher = (input: string, init: RequestInit) => Promise<unknown>;

/**
 * True when this network reaches the origin. Any answer at all means the way is open, even a refusal (the
 * storage refuses a request that is not signed): what never comes on a blocked network is the answer itself.
 * Asked the way the `<video>` asks (no CORS, with credentials) so the browser reuses the connection for the file.
 */
export async function probeOrigin(origin: string, options: { timeoutMs?: number; fetcher?: Fetcher; path?: string } = {}): Promise<boolean> {
  const fetcher = options.fetcher ?? (typeof fetch === 'function' ? (input: string, init: RequestInit) => fetch(input, init) : null);
  if (!fetcher) return true; // nothing to check with: the usual way
  const controller = typeof AbortController === 'function' ? new AbortController() : null;
  let timer: ReturnType<typeof setTimeout> | undefined;
  const late = new Promise<boolean>(resolve => {
    timer = setTimeout(() => { resolve(false); controller?.abort(); }, options.timeoutMs ?? PROBE_TIMEOUT_MS);
  });
  let asked: Promise<boolean>;
  try {
    asked = fetcher(`${origin}${options.path ?? '/'}`, { mode: 'no-cors', credentials: 'include', cache: 'no-store', signal: controller?.signal })
      .then(() => true, () => false);
  } catch {
    asked = Promise.resolve(false);
  }
  try {
    return await Promise.race([asked, late]);
  } finally {
    clearTimeout(timer);
  }
}

interface Watch { origin: string; last: { at: number; reachable: boolean } | null; checking: Promise<boolean> | null }

/**
 * Whether our own server answers. Asked only when the storage did not: with neither answering, the viewer is
 * simply without a connection (a tunnel, a lift), and the server would be of no more use than the storage.
 * A browser that says it is offline is taken at its word. The page's own address always has /health.
 */
function ownServerAnswers(): Promise<boolean> {
  try {
    if (typeof navigator !== 'undefined' && navigator.onLine === false) return Promise.resolve(false);
    return probeOrigin(location.origin, { path: '/health' });
  } catch {
    return Promise.resolve(true);
  }
}

let watch: Watch | null = null;
let probe: (origin: string) => Promise<boolean> = origin => probeOrigin(origin);
let probeOwn: () => Promise<boolean> = ownServerAnswers;

/**
 * The app says where the video files come from as soon as it knows, long before a video is opened, and the
 * storage is checked at once. With no storage (the files come from our own server) there is nothing to check.
 */
export function watchStorage(origin: string | null | undefined): void {
  if (!origin) return;
  void checkStorage(0, origin);
}

/** The storage being watched, if any. */
export function watchedStorage(): string | null {
  return watch?.origin ?? null;
}

/** What the last check found: true (it answers), false (it does not) or null (never checked). */
export function storageReachable(): boolean | null {
  return watch?.last ? watch.last.reachable : null;
}

/**
 * Whether the way through the storage is open: false only when the storage does not answer from this network
 * WHILE our own server does, which is the one case the server can help. With neither answering the viewer has
 * no connection at all: the answer is true (there is nothing to change to), nothing is remembered, and the
 * next call asks again.
 *
 * A check not older than `maxAgeMs` answers at once (0 always asks again); one under way is waited for, never
 * doubled. Null when no storage is known: there is nothing to ask. A storage out of reach holds the tab on
 * the server; one that answers lifts the hold a failed check made.
 */
export function checkStorage(maxAgeMs: number = PROBE_FRESH_MS, origin?: string | null): Promise<boolean> | null {
  if (origin && watch?.origin !== origin) watch = { origin, last: null, checking: null };
  const current = watch;
  if (!current) return null;
  if (current.checking) return current.checking;
  if (current.last && maxAgeMs > 0 && Date.now() - current.last.at <= maxAgeMs) return Promise.resolve(current.last.reachable);
  const checking = probe(current.origin).catch(() => false).then(async answered => {
    // nothing from the storage: is it the storage, or is the viewer without a connection?
    const offline = !answered && !(await probeOwn().catch(() => false));
    current.checking = null;
    if (offline) {
      current.last = null;
      return true;
    }
    current.last = { at: Date.now(), reachable: answered };
    if (watch === current) {
      if (answered) liftServerHold(true);
      else holdServer('probe');
    }
    return answered;
  });
  current.checking = checking;
  return checking;
}

/** False when the viewer is simply without a connection: then no other file would play any better. */
export async function hasConnection(origin?: string | null): Promise<boolean> {
  const checking = checkStorage(PROBE_RECHECK_MS, origin);
  if (!checking) return typeof navigator === 'undefined' || navigator.onLine !== false;
  await checking;
  return storageReachable() !== null;
}

/**
 * For the tests: forgets the storage, what was found about it and the hold. `prober` replaces the request to the
 * storage and `ownProber` the one to our own server (which answers, unless told otherwise).
 */
export function resetDelivery(prober?: (origin: string) => Promise<boolean>, ownProber?: () => Promise<boolean>): void {
  watch = null;
  rememberedHold = null;
  probe = prober ?? (origin => probeOrigin(origin));
  probeOwn = ownProber ?? (prober ? () => Promise.resolve(true) : ownServerAnswers);
  try { tabStorage()?.removeItem(VIA_SERVER_KEY); } catch { /* nothing kept */ }
}
