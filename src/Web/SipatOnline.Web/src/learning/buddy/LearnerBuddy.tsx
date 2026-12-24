import { useEffect, useEffectEvent, useRef, useState } from 'react';
import type { BuddyBrand } from '@/branding';
import { cn } from '@/lib/utils';
import type { BuddyScene } from './buddyScene';
import type { BuddyParts } from './catalog';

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
export default function LearnerBuddy({ done, total, storageKey, className, stage = false, parts, platform, brand, poster = false, onReady }: {
  done: number;
  total: number;
  /** the character, as its parts of the library (see catalog.ts) */
  parts: BuddyParts;
  /** who and which training: the memory of what was already celebrated is kept by this */
  storageKey: string;
  className?: string;
  /** on its platform, with one marker for each day: for where there is room to show it large */
  stage?: boolean;
  /** the colours of the platform, in place of the SIPAT green (CSS hex) */
  platform?: { base: string; rim: string };
  /** the company the character is of: its colours on the uniform, its logo on the hard hat or on the badge */
  brand?: BuddyBrand | null;
  /**
   * Its picture is already standing where it goes (see BuddyFigure): nothing shows here until the character itself is
   * ready, and it comes on its feet, taking the picture's place.
   */
  poster?: boolean;
  /** the character is on the screen */
  onReady?: () => void;
}) {
  const [supported] = useState(canShowBuddy);
  // shown: the scene is on the screen (the platform, when there is one); ready: the character has arrived
  const [shown, setShown] = useState(false);
  const [ready, setReady] = useState(false);
  const box = useRef<HTMLDivElement>(null);
  const scene = useRef<BuddyScene | null>(null);
  const progress = useRef({ done, total });
  progress.current = { done, total };
  const arrived = useRef(onReady);
  arrived.current = onReady;
  // what the character is made of, in one word: another one is another scene
  const made = [...parts.meshes, parts.palette, parts.hair ?? ''].join('|');

  // the scene is made again only when what it is made of changes (below), not each time these objects are new
  const recipe = useEffectEvent(() => ({ parts, platform, brand }));
  useEffect(() => {
    if (!supported || !box.current) return;
    const { parts, platform, brand } = recipe();
    const container = box.current;
    let cancelled = false;
    // the page comes first, and right after it the 3D; the character's files are asked for at the same time as the code
    for (const url of [...parts.meshes, parts.moves]) void fetch(url).catch(() => undefined);
    const start = (attempt = 1) => {
      void import('./buddyScene').then(({ createBuddyScene }) => {
        if (cancelled) return;
        try {
          scene.current = createBuddyScene(container, () => { if (!cancelled) { setReady(true); arrived.current?.(); } }, {
            calm: wantsCalm(), days: stage ? progress.current : undefined, parts, platform, brand, standing: poster,
            onFail: () => {
              if (cancelled) return;
              // the character's file did not come: the stage is taken away, and what was under it stays as it is
              console.warn('Personagem 3D não carregou.');
              scene.current?.dispose();
              scene.current = null;
              setShown(false);
            },
          });
          setShown(true);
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
    const idle = window.requestIdleCallback ? window.requestIdleCallback(() => start(), { timeout: 300 }) : window.setTimeout(() => start(), 50);
    return () => {
      cancelled = true;
      if (window.cancelIdleCallback) window.cancelIdleCallback(idle); else window.clearTimeout(idle);
      scene.current?.dispose();
      scene.current = null;
    };
  }, [supported, stage, made, platform?.base, platform?.rim, brand?.primary, brand?.accent, brand?.logo, poster]);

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

  if (!supported) return null;
  // while it comes: a soft shape of the character breathing in its place. On the platform, the markers take over as soon
  // as the scene is up, rippling until the character lands. Over its picture there is nothing to wait with: the picture
  // is what is seen, and the scene only shows once the character is whole.
  const waiting = !poster && !ready && !(shown && stage);
  const visible = poster ? ready && shown : shown;
  return (
    <div aria-hidden="true" className={cn('relative shrink-0', className)}>
      {!poster && <div className={cn('pointer-events-none absolute inset-0 flex flex-col items-center justify-end gap-[3%] pb-[9%] transition-opacity duration-300',
        waiting ? 'opacity-100' : 'opacity-0')}>
        <span className="h-[44%] w-[28%] animate-pulse rounded-[45%] bg-white/10" />
        <span className="h-[5%] w-[52%] animate-pulse rounded-[50%] bg-white/15" />
      </div>}
      <div className={cn('absolute inset-0 transition-opacity duration-500 motion-reduce:transition-none', visible ? 'opacity-100' : 'pointer-events-none opacity-0')} ref={box} />
    </div>
  );
}
