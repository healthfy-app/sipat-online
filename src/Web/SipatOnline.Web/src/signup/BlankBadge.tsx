import { cn } from '@/lib/utils';
import { cardBand, cardTheme } from './cardColors';
import { ribbon, steel } from './textures';

/** The strap with a badge nobody's yet, over a queue with nobody in it. */
export default function BlankBadge({ color }: { color: string | null }) {
  return <div aria-hidden="true" className="grid justify-items-center" style={cardTheme(color)}>
    <div className="grid origin-top justify-items-center motion-safe:animate-hang">
      <div className="grid origin-top justify-items-center motion-safe:animate-sway">
        <span className="block h-9 w-3" style={ribbon} />
        <span className="relative z-10 -mt-px block h-2.5 w-4.5 rounded-[3px] shadow-[0_1px_2px_rgb(0_0_0/35%)] ring-1 ring-black/10" style={steel} />
        <div className="relative -mt-1 grid w-24 justify-items-center overflow-hidden rounded-xl bg-card shadow-card-hover ring-1 ring-black/5">
          <span className={cn('relative block h-11 w-full', cardBand)}><span className="absolute top-2 left-1/2 h-1.5 w-7 -translate-x-1/2 rounded-full bg-[#0b1512]/70" /></span>
          <span className="relative -mt-5 block size-10 rounded-full border-[3px] border-card bg-(--company-soft)" />
          <span className="mt-2 block h-2 w-14 rounded-full bg-muted" /><span className="mt-1.5 block h-1.5 w-9 rounded-full bg-muted" />
          <span className="mt-3 block h-3.5 w-full bg-(--company-soft)" />
        </div>
      </div>
    </div>
  </div>;
}
