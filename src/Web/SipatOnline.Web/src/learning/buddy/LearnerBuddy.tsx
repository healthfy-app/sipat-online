import { useEffect, useRef, useState, type ReactNode } from 'react';
import { cn } from '@/lib/utils';
import type { BuddyScene } from './buddyScene';

/**
 * The 3D only comes where it is welcome: a device that draws it and a person who has not asked to save data.
 * Everywhere else the card stays exactly as it is without the character.
 */
function canShowBuddy() {
  if (typeof window === 'undefined' || !('WebGLRenderingContext' in window)) return false;
  const connection = (navigator as Navigator & { connection?: { saveData?: boolean } }).connection;
  return !connection?.saveData;
}

const seenKey = (key: string) => `sipat:buddy-done:${key}`;
/** who asked the device for less motion gets the character standing still */
function wantsCalm() {
  return typeof window.matchMedia === 'function' && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
}

function readSeen(key: string): number | null {
  try {
    const saved = localStorage.getItem(seenKey(key));
    return saved === null ? null : Number(saved);
  } catch { return null; }
}
function writeSeen(key: string, done: number) {
  try { localStorage.setItem(seenKey(key), String(done)); } catch { /* private mode: it just greets next time */ }
}

/**
 * The character of the participant's home. It arrives after the page is already on the screen, waves, jumps when tapped
 * and cheers when the person comes back with one more day done than the last time this device saw.
 */
export default function LearnerBuddy({ done, total, storageKey, className, fallback, stage = false }: {
  done: number;
  total: number;
  /** who and which training: the memory of what was already celebrated is kept by this */
  storageKey: string;
  className?: string;
  /** on its platform, with one marker for each day: for where there is room to show it large */
  stage?: boolean;
  /** what stays in the place of the character where the 3D does not come */
  fallback?: ReactNode;
}) {
  const [supported] = useState(canShowBuddy);
  const [ready, setReady] = useState(false);
  const box = useRef<HTMLDivElement>(null);
  const scene = useRef<BuddyScene | null>(null);
  const progress = useRef({ done, total });
  progress.current = { done, total };

  useEffect(() => {
    if (!supported || !box.current) return;
    const container = box.current;
    let cancelled = false;
    // the page comes first: the 3D is fetched when the browser has a free moment
    const start = (attempt = 1) => {
      void import('./buddyScene').then(({ createBuddyScene }) => {
        if (cancelled) return;
        try {
          scene.current = createBuddyScene(container, () => { if (!cancelled) setReady(true); },
            { calm: wantsCalm(), days: stage ? progress.current : undefined });
        } catch (reason) {
          // the device refused the 3D: the card stays without the character
          console.warn('Personagem 3D indisponível neste aparelho.', reason);
        }
      }).catch(reason => {
        // a hiccup of the network gets a second try; after that the card stays without the character
        if (attempt < 2 && !cancelled) window.setTimeout(() => start(attempt + 1), 1500);
        else console.warn('Personagem 3D não carregou.', reason);
      });
    };
    const idle = window.requestIdleCallback ? window.requestIdleCallback(() => start(), { timeout: 2500 }) : window.setTimeout(() => start(), 600);
    return () => {
      cancelled = true;
      if (window.cancelIdleCallback) window.cancelIdleCallback(idle); else window.clearTimeout(idle);
      scene.current?.dispose();
      scene.current = null;
    };
  }, [supported, stage]);

  useEffect(() => {
    if (!ready || !scene.current) return;
    const seen = readSeen(storageKey);
    scene.current.setDays(done);
    const finished = total > 0 && done >= total;
    if (seen !== null && done > seen) scene.current.celebrate(finished ? 'all' : 'day');
    // a finished training is cheered on every visit, with the big party kept for the first time
    else if (finished) scene.current.celebrate('day');
    else if (seen === null) scene.current.greet();
    if (seen !== done) writeSeen(storageKey, done);
  }, [ready, done, total, storageKey]);

  if (!supported) return fallback ? <>{fallback}</> : null;
  return (
    <div aria-hidden="true" className={cn('relative shrink-0', className)}>
      {!ready && fallback && <div className="absolute inset-0 grid place-items-center">{fallback}</div>}
      <div className={cn('absolute inset-0 transition-opacity duration-500', ready ? 'opacity-100' : 'opacity-0')} ref={box} />
    </div>
  );
}
