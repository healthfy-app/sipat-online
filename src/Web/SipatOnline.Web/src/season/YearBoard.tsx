import { cn } from '@/lib/utils';
import { yearWished } from './calendar';
import { useSeason } from './useSeason';

/** Where the board hangs: from the top of the sign-in's dark panel, or from the line under the brand in the side menu. */
const places = {
  panel: 'top-0 left-[46%] -translate-x-full text-[1.4375rem] max-[761px]:right-[clamp(1.25rem,6vw,2.5rem)] max-[761px]:left-auto max-[761px]:translate-x-0 max-[761px]:text-base',
  menu: 'top-full right-2 text-[0.8125rem] max-[861px]:hidden',
};

/**
 * The year that begins, at New Year: a small board of flaps, as the one of a factory that counts its days without
 * accidents. When the page opens the last number turns, once, from the old year to the new; with less motion the new
 * year is simply there. Everything is measured by the size of its letter.
 */
export function YearBoard({ place }: { place: keyof typeof places }) {
  if (useSeason() !== 'ano-novo') return null;
  const year = yearWished(new Date());
  const before = String(year - 1);
  return (
    <div aria-label={`Feliz ${year}`} className={cn('pointer-events-none absolute font-title font-extrabold text-signal select-none', places[place])} role="img">
      <span className="mx-[0.55em] block h-[0.6em] border-x border-moss-251/50" />
      <span className="flex gap-[0.13em]">
        {[...String(year)].map((digit, index) => <Flap before={before[index]} digit={digit} key={index} />)}
      </span>
    </div>
  );
}

/** One number of the board. When it is not the one of the year before, the old flap falls and the new one lands. */
function Flap({ digit, before }: { digit: string; before: string }) {
  const turns = digit !== before;
  return (
    <span className="relative block h-[1.52em] w-[1.12em] rounded-[0.26em] shadow-[0_0.2em_0.5em_rgb(0_0_0/20%)] perspective-[5em]">
      <Half digit={digit} />
      <Half digit={before} lower />
      {turns && <Half className="opacity-0 motion-safe:animate-flap-away" digit={before} />}
      {turns && <Half className="motion-safe:animate-flap-land" digit={digit} lower />}
      <span className="absolute inset-x-0 top-1/2 h-px -translate-y-1/2 bg-forest-deep/80" />
    </span>
  );
}

function Half({ digit, lower = false, className }: { digit: string; lower?: boolean; className?: string }) {
  return (
    <span className={cn('absolute inset-x-0 h-1/2 overflow-hidden', lower ? 'bottom-0 origin-top rounded-b-[0.26em] bg-forest' : 'top-0 origin-bottom rounded-t-[0.26em] bg-fern-626', className)}>
      <span className={cn('absolute inset-x-0 text-center leading-[1.52em]', lower ? 'bottom-0' : 'top-0')}>{digit}</span>
    </span>
  );
}
