import { useContext, useEffect, useRef, useState, type CSSProperties } from 'react';
import { BuddyBrandContext, sipatBrand } from '@/branding';
import { cn } from '@/lib/utils';
import { partsOf } from './catalog';
import LearnerBuddy from './LearnerBuddy';
import { useBuddyPicture } from './useBuddyPicture';

const piece = 'absolute left-1/2 -translate-x-1/2';
const side = 'bg-[linear-gradient(90deg,color-mix(in_srgb,var(--stand-base)_30%,black),color-mix(in_srgb,var(--stand-base)_50%,black))]';
const wall = 'bg-[linear-gradient(90deg,var(--color-moss-454),var(--color-moss-445)_24%,var(--color-moss-326)_37%,var(--color-moss-261)_50%,var(--color-moss-227)_63%,var(--color-moss-207)_76%,var(--color-moss-204))]';

/**
 * The platform of the 3D scene (see buddyScene), drawn flat: the same place, size and colours as its camera shows them,
 * in parts of the height of the box. The picture stands on it where the character will, so nothing jumps when it comes
 * alive, and where the 3D never comes the character still stands on the company's colour.
 */
function Platform() {
  return <>
    {/* the base, in the company's colour: its side, dark, and its top, lit */}
    <span className={cn(piece, side, 'top-[86.6%] aspect-[18.65/1] h-[4.6%]')} />
    <span className={cn(piece, side, 'top-[77.55%] aspect-[3.15/1] h-[27.25%] rounded-[50%]')} />
    <span className={cn(piece, 'top-[72.95%] aspect-[3.15/1] h-[27.25%] rounded-[50%] bg-[linear-gradient(90deg,color-mix(in_srgb,var(--stand-base)_75%,white),color-mix(in_srgb,var(--stand-base)_84%,white)_50%,color-mix(in_srgb,var(--stand-base)_86%,white))]')} />
    {/* the white drum: its wall, darker away from the light, and its top, with the rim and the shadow of who stands on it */}
    <span className={cn(piece, wall, 'top-[74.5%] aspect-[3.2/1] h-[22.2%] rounded-[50%]')} />
    <span className={cn(piece, wall, 'top-[78.15%] aspect-[10.38/1] h-[7.45%] [clip-path:polygon(0_0,100%_0,95.9%_100%,4.1%_100%)]')} />
    <span className={cn(piece, 'top-[67.2%] aspect-[3.65/1] h-[21.9%] rounded-[50%] border-4 border-[color-mix(in_srgb,var(--stand-rim)_72%,var(--color-moss-68))] bg-moss-68 bg-[radial-gradient(35%_33%_at_50%_40%,rgb(0_0_0/36%),rgb(0_0_0/18%)_45%,transparent)]')} />
  </>;
}

/**
 * A character of the library where it stands large (the profile, the editor of the avatar). Its picture is there from
 * the first moment: it weighs a fraction of the 3D and asks nothing of the device. Where the company has the 3D on, the
 * character comes alive in the picture's place as soon as it is ready; where it is off, or the device does not draw it,
 * or its files do not come, the picture is what stays. The picture is the 3D standing still, taken by the same camera
 * (studio.ts) and in the same colours of the company: the only thing that changes when it comes alive is that it moves.
 */
export default function BuddyFigure({ look, live, platform, storageKey, className, onAlive }: {
  /** a look of the library (see catalog.ts) */
  look: string;
  /** the company has the 3D on */
  live: boolean;
  /** the colours of the platform, in place of the SIPAT green (CSS hex) */
  platform?: { base: string; rim: string };
  /** see LearnerBuddy */
  storageKey: string;
  className?: string;
  /** what is on the screen became the 3D character (true) or its picture again (false) */
  onAlive?: (alive: boolean) => void;
}) {
  const figure = useBuddyPicture(look, 'corpo');
  const brand = useContext(BuddyBrandContext) ?? sipatBrand;
  const [pictured, setPictured] = useState(false);
  // the look the 3D is asked for, and the one whose 3D has arrived
  const [settled, setSettled] = useState<string | null>(null);
  const [arrived, setArrived] = useState<string | null>(null);
  const first = useRef(true);

  useEffect(() => {
    if (!live) return;
    // going through the looks one after the other, only the one the person stops on comes alive: the pictures keep up
    const wait = window.setTimeout(() => { first.current = false; setSettled(look); }, first.current ? 0 : 350);
    return () => window.clearTimeout(wait);
  }, [live, look]);

  const parts = live && settled === look ? partsOf(look) : null;
  const alive = parts !== null && arrived === look;
  const tell = useRef(onAlive);
  tell.current = onAlive;
  useEffect(() => { tell.current?.(alive); }, [alive]);

  return <div aria-hidden="true" className={cn('relative', className)}>
    {/*
      The picture leaves a moment after the character starts to show over it, so the two are never both faint; and on
      another look it is back at once, with nothing fading: the stage is never empty.
    */}
    <div className={cn('pointer-events-none absolute inset-0 overflow-hidden', alive ? 'opacity-0 transition-opacity delay-200 duration-500 motion-reduce:transition-none' : 'opacity-100')}
      style={{ '--stand-base': platform?.base ?? 'var(--color-action)', '--stand-rim': platform?.rim ?? 'var(--color-mint)' } as CSSProperties}>
      <Platform />
      {/* where the camera of the stage sees it: figureFrame, in catalog.ts, says what of the box the picture is */}
      {figure && <img alt="" className={cn('absolute top-[12%] left-1/2 h-[70%] w-auto max-w-none -translate-x-1/2 transition-opacity duration-300 motion-reduce:transition-none',
        pictured ? 'opacity-100' : 'opacity-0')} decoding="async" draggable={false} onLoad={() => setPictured(true)} src={figure} />}
    </div>
    {parts && <LearnerBuddy className="absolute inset-0" done={0} key={look} onReady={() => setArrived(look)} brand={brand} parts={parts} platform={platform} poster stage
      storageKey={storageKey} total={0} />}
  </div>;
}
