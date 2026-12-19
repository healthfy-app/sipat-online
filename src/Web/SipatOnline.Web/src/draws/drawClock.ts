import { useCallback, useEffect, useRef, useState } from 'react';
import { ApiError, type DrawLive } from '@/api';

/** What one answer tells of the server's clock: how far ahead of this device's it runs, and how long the trip took. */
export interface ClockSample { offset: number; trip: number }

/**
 * The server's clock read from one answer. The server wrote `now` as the answer left, and the answer took about half
 * the trip to arrive: the half is a guess, so a shorter trip tells the clock more exactly.
 */
export function sampleOf(serverNow: string, trip: number, deviceNow: number): ClockSample {
  const took = Math.max(0, trip);
  return { offset: Date.parse(serverNow) + took / 2 - deviceNow, trip: took };
}

/** Two samples that disagree by more than their trips allow, plus this, mean the device's own clock was moved. */
const SLACK_MS = 40;

/** The sample to trust: the one of the shorter trip, unless the new one shows the device's clock was moved. */
export function betterSample(kept: ClockSample | null, next: ClockSample): ClockSample {
  if (!kept || next.trip <= kept.trip) return next;
  return Math.abs(next.offset - kept.offset) > (next.trip + kept.trip) / 2 + SLACK_MS ? next : kept;
}

/** Far from the hour the screen asks once a minute. */
const IDLE_MS = 60_000;
/** Its last look before the hour, to set the clock and see that nothing changed. */
const LAST_LOOK_MS = 12_000;
/** Its first look after the hour: the platform has drawn by then. */
const FIRST_RESULT_MS = 1_200;
/** A whole company asks at the same moments: each screen takes its own share of this, so they do not all arrive together. */
const SPREAD_MS = 2_000;
/** While someone draws by hand, the result may come at any moment. */
const HAND_MS = 5_000;
/** After a failure (no network, the server restarting) the screen tries again. */
const RETRY_MS = 5_000;

/**
 * When the screen asks again, in milliseconds from now; null when nothing more can change. `spread` (0 to 1) is this
 * screen's own share of the moments a whole company asks together. Past the hour it asks often and then less and less:
 * a draw that did not come is not asked for by everyone for ever.
 */
export function nextLook(live: DrawLive, now: number, spread: number): number | null {
  if (live.status === 'Published' || live.status === 'Cancelled') return null;
  const at = live.scheduledAt ? Date.parse(live.scheduledAt) : null;
  if (at === null) return live.status === 'Running' ? HAND_MS + spread * SPREAD_MS / 2 : IDLE_MS + spread * SPREAD_MS * 5;
  const left = at - now;
  if (left > 0) {
    const last = left - LAST_LOOK_MS - spread * SPREAD_MS;
    return last > 0 ? Math.min(IDLE_MS + spread * SPREAD_MS * 5, last) : left + FIRST_RESULT_MS + spread * SPREAD_MS;
  }
  const late = -left;
  return (late < 15_000 ? 2_000 : late < 60_000 ? 4_000 : late < 600_000 ? 10_000 : IDLE_MS) + spread * SPREAD_MS / 5;
}

/** How the screen stands with the server: asking for the first time, in step with its clock, or out of reach for now. */
export type DrawLink = 'opening' | 'synced' | 'lost';

export interface LiveDraw {
  live: DrawLive | null;
  /** The server's clock now, in milliseconds: the same instant on every screen. */
  now: () => number;
  link: DrawLink;
  /** The draw is not there for who looks: none, cancelled, or of another audience. */
  missing: boolean;
}

/**
 * A draw as its screen shows it, kept in step with the server: read now and again (often only around the hour), with the
 * server's clock taken from each answer, so the countdown and the winners are on every screen at the same instant.
 * A screen that was asleep (a locked phone, another tab) asks as soon as it is looked at again.
 */
export function useDrawLive(read: () => Promise<DrawLive>): LiveDraw {
  const [live, setLive] = useState<DrawLive | null>(null);
  const [link, setLink] = useState<DrawLink>('opening');
  const [missing, setMissing] = useState(false);
  const sample = useRef<ClockSample | null>(null);
  const now = useCallback(() => Date.now() + (sample.current?.offset ?? 0), []);

  useEffect(() => {
    let alive = true;
    let asking = false;
    let settled = false;
    let timer = 0;
    const spread = Math.random();
    const look = async () => {
      window.clearTimeout(timer);
      if (asking || settled) return;
      asking = true;
      const sent = performance.now();
      try {
        const next = await read();
        if (!alive) return;
        sample.current = betterSample(sample.current, sampleOf(next.now, performance.now() - sent, Date.now()));
        setLive(next);
        setLink('synced');
        const wait = nextLook(next, now(), spread);
        if (wait === null) settled = true;
        else timer = window.setTimeout(look, wait);
      } catch (failure) {
        if (!alive) return;
        // refused or not there: asking again would not change it
        if (failure instanceof ApiError && failure.status >= 400 && failure.status < 500) { settled = true; setMissing(true); return; }
        setLink(current => (current === 'opening' ? current : 'lost'));
        timer = window.setTimeout(look, RETRY_MS + spread * SPREAD_MS);
      } finally { asking = false; }
    };
    void look();
    const wake = () => { if (document.visibilityState === 'visible') void look(); };
    document.addEventListener('visibilitychange', wake);
    window.addEventListener('online', wake);
    return () => {
      alive = false;
      window.clearTimeout(timer);
      document.removeEventListener('visibilitychange', wake);
      window.removeEventListener('online', wake);
    };
  }, [read, now]);

  return { live, now, link, missing };
}

/** The server's clock in whole seconds, turning on the server's own second: every screen changes its number together. */
export function useServerSecond(now: () => number): number {
  const [second, setSecond] = useState(() => Math.floor(now() / 1000));
  useEffect(() => {
    let timer = 0;
    const tick = () => {
      const at = now();
      setSecond(Math.floor(at / 1000));
      // a little past the turn, so a timer that fires early does not show the old second twice
      timer = window.setTimeout(tick, 1000 - (at % 1000) + 12);
    };
    tick();
    return () => window.clearTimeout(timer);
  }, [now]);
  return second;
}

/**
 * Something read from the server's clock many times a second (where a winner's turn stands), given to the screen only
 * when it changes. It rests while the screen is not looked at, and is right again the moment it is.
 */
export function useClocked<T>(now: () => number, read: (at: number) => T, same: (a: T, b: T) => boolean): T {
  const [value, setValue] = useState(() => read(now()));
  const shown = useRef(value);
  useEffect(() => {
    let frame = 0;
    const turn = () => {
      const next = read(now());
      if (!same(shown.current, next)) { shown.current = next; setValue(next); }
      frame = window.requestAnimationFrame(turn);
    };
    turn();
    return () => window.cancelAnimationFrame(frame);
  }, [now, read, same]);
  return value;
}
