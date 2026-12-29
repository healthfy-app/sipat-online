import { useContext, useEffect, useEffectEvent, useRef, useState } from 'react';
import { BuddyBrandContext, sipatBrand } from '@/branding';
import { insist } from '@/lib/insist';
import { cn } from '@/lib/utils';
import { draws3d } from './device';
import { nameOf } from './look';
import type { Shot } from './shots';
import type { Look } from './traits/fields';

/**
 * The picture of a character, in the colours and with the logo of the company on the screen. The device takes it when it
 * is about to be seen (photographer.ts), and again when the character changes: until then the one before stays. The browser
 * may also take away what was drawn, with the graphics card: it is taken once more as soon as there is where to.
 */
export function BuddyPicture({ look, shot, className, onFail }: {
  look: Look; shot: Shot; className?: string;
  /** this device does not draw it: something else has to stand here */
  onFail?: () => void;
}) {
  const canvas = useRef<HTMLCanvasElement>(null);
  const brand = useContext(BuddyBrandContext) ?? sipatBrand;
  const [taken, setTaken] = useState(false);
  // its size in points of the screen, known once it is near
  const [size, setSize] = useState('');
  const [losses, setLosses] = useState(0);

  useEffect(() => {
    const picture = canvas.current;
    if (!picture) return;
    let near = false;
    const measure = () => {
      const { clientWidth, clientHeight } = picture;
      const points = Math.min(window.devicePixelRatio || 1, 2);
      if (near && clientWidth && clientHeight) setSize(`${Math.round(clientWidth * points)} ${Math.round(clientHeight * points)}`);
    };
    const sight = new IntersectionObserver(entries => { near ||= entries.some(entry => entry.isIntersecting); measure(); }, { rootMargin: '160px' });
    const form = new ResizeObserver(measure);
    sight.observe(picture);
    form.observe(picture);
    const again = () => setLosses(count => count + 1);
    picture.addEventListener('contextrestored', again);
    return () => { sight.disconnect(); form.disconnect(); picture.removeEventListener('contextrestored', again); };
  }, []);

  const fail = useEffectEvent(() => onFail?.());
  const order = useEffectEvent((picture: HTMLCanvasElement, take: typeof import('./studio/photographer').takePicture) => take({
    look, brand, shot, canvas: picture,
    done(well) { if (well) setTaken(true); else fail(); },
  }));
  const name = nameOf(look);
  useEffect(() => {
    const picture = canvas.current;
    if (!picture || !size) return;
    if (!draws3d()) { fail(); return; }
    let giveUp = () => {};
    let current = true;
    insist(() => import('./studio/photographer')).then(({ takePicture }) => {
      if (!current) return;
      const [wide, tall] = size.split(' ').map(Number);
      // giving a canvas a size also clears it
      if (picture.width !== wide || picture.height !== tall) { picture.width = wide; picture.height = tall; }
      giveUp = order(picture, takePicture);
    }, () => { if (current) fail(); });
    return () => { current = false; giveUp(); };
  }, [name, shot, size, losses, brand.primary, brand.accent, brand.logo]);

  return <canvas aria-hidden="true" className={cn('block size-full transition-opacity duration-300 motion-reduce:transition-none', !taken && 'opacity-0', className)} height={1} ref={canvas} width={1} />;
}
