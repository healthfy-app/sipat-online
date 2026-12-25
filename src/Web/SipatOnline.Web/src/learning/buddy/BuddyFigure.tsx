import { useContext, useEffect, useEffectEvent, useRef, useState, type ReactNode, type RefObject } from 'react';
import { BuddyBrandContext, sipatBrand } from '@/branding';
import { cn } from '@/lib/utils';
import type { Framing } from './stage/aim';
import type { BuddyScene } from './stage/buddyScene';
import { draws3d, savesData, wantsCalm } from './device';
import { nameOf } from './look';
import type { PlatformColors } from './stage/platform';
import type { Look } from './traits/fields';

const close = (scene: RefObject<BuddyScene | null>) => { scene.current?.dispose(); scene.current = null; };

/**
 * A character where it stands large (the profile, the ranking, the editor of the avatar), on a platform in the company's
 * colour. It arrives from above, looks at the pointer, blinks, jumps when tapped and turns when dragged. Where the
 * company has the movement off, and for who asked the device for less motion, it stands still, and still turns.
 */
export default function BuddyFigure({ look, live, platform, framing = 'body', turn = 0, cheers = 0, className, onReady, children }: {
  look: Look;
  /** the company has the character moving */
  live: boolean;
  platform: PlatformColors;
  /** how near it is seen, and which side of it (in degrees) */
  framing?: Framing;
  turn?: number;
  /** one more than before, and it cheers, with confetti */
  cheers?: number;
  className?: string;
  /** the character is on the screen */
  onReady?: () => void;
  /** what stands in its place where the device does not draw it */
  children?: ReactNode;
}) {
  const brand = useContext(BuddyBrandContext) ?? sipatBrand;
  const box = useRef<HTMLDivElement>(null);
  const scene = useRef<BuddyScene | null>(null);
  // set: the platform is on the screen, waiting for who stands on it
  const [state, setState] = useState<'coming' | 'set' | 'here' | 'never'>(() => (draws3d() ? 'coming' : 'never'));
  const [still] = useState(() => wantsCalm() || savesData());
  const calm = !live || still;

  const open = useEffectEvent((container: HTMLElement, make: typeof import('./stage/buddyScene').createBuddyScene) => {
    scene.current = make(container, {
      look, brand, platform, calm, framing, turn,
      onReady() { setState('here'); onReady?.(); },
      onFail() { close(scene); setState('never'); },
    });
    if (!calm) setState('set');
  });
  useEffect(() => {
    const container = box.current;
    if (!container || !draws3d()) return;
    let current = true;
    const start = (attempt: number) => {
      import('./stage/buddyScene').then(({ createBuddyScene }) => {
        if (!current) return;
        try { open(container, createBuddyScene); } catch (reason) {
          console.warn('Personagem 3D indisponível neste aparelho.', reason);
          setState('never');
        }
      }, (reason: unknown) => {
        if (!current) return;
        // a hiccup of the network gets a second try
        if (attempt < 2) { window.setTimeout(() => start(attempt + 1), 1500); return; }
        console.warn('Personagem 3D não carregou.', reason);
        setState('never');
      });
    };
    start(1);
    return () => { current = false; close(scene); setState('coming'); };
  }, [calm, platform.base, platform.rim]);

  const name = nameOf(look);
  const dress = useEffectEvent(() => scene.current?.wear(look, brand));
  useEffect(() => { dress(); }, [name, brand.primary, brand.accent, brand.logo]);
  useEffect(() => { scene.current?.show(framing, turn); }, [framing, turn]);
  useEffect(() => { if (cheers) scene.current?.cheer(); }, [cheers]);

  return <div aria-hidden="true" className={cn('relative', className)}>
    {/* while the page brings it: a soft shape of the character, breathing in its place */}
    <div className={cn('pointer-events-none absolute inset-0 flex flex-col items-center justify-end gap-[3%] pb-[9%] transition-opacity duration-300 motion-reduce:transition-none', state !== 'coming' && 'opacity-0')}>
      <span className="h-[44%] w-[24%] animate-pulse rounded-[45%] bg-white/10 motion-reduce:animate-none" />
      <span className="h-[5%] w-[42%] animate-pulse rounded-[50%] bg-white/15 motion-reduce:animate-none" />
    </div>
    <div className={cn('absolute inset-0 transition-opacity duration-500 motion-reduce:transition-none', state === 'coming' || state === 'never' ? 'pointer-events-none opacity-0' : 'opacity-100')} ref={box} />
    {state === 'never' && children}
  </div>;
}
