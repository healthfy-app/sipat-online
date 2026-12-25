import { cn } from '../lib/cn';
import { yearWished } from './calendar';
import { useSeason } from './useSeason';

/**
 * The year that begins, at New Year: a small board of flaps, as the one of a factory that counts its days without
 * accidents, hanging from the bar. When the page opens the last number turns, once, from the old year to the new;
 * with less motion the new year is simply there. Everything is measured by the size of its letter.
 */
export function YearBoard() {
  if (useSeason() !== 'ano-novo') return null;
  const year = yearWished(new Date());
  const before = String(year - 1);
  return (
    <div role="img" aria-label={`Feliz ${year}`} className="pointer-events-none absolute top-0 left-1/2 -translate-x-1/2 font-display text-[19px] font-extrabold text-signal select-none lg:text-[23px]">
      <span className="mx-[0.55em] block h-[0.6em] border-x border-moss-231/50" />
      <span className="flex gap-[0.13em]">
        {[...String(year)].map((digit, place) => <Flap key={place} digit={digit} before={before[place]} />)}
      </span>
    </div>
  );
}

/** One number of the board. When it is not the one of the year before, the old flap falls and the new one lands. */
function Flap({ digit, before }: { digit: string; before: string }) {
  const turns = digit !== before;
  return (
    <span className="relative block h-[1.52em] w-[1.12em] rounded-[0.26em] shadow-[0_0.3em_0.7em_rgb(0_0_0/28%)] perspective-[5em]">
      <Half digit={digit} />
      <Half digit={before} lower />
      {turns && <Half digit={before} className="opacity-0 motion-safe:animate-flap-away" />}
      {turns && <Half digit={digit} lower className="motion-safe:animate-flap-land" />}
      <span className="absolute inset-x-0 top-1/2 h-px -translate-y-1/2 bg-forest-950/80" />
    </span>
  );
}

function Half({ digit, lower = false, className }: { digit: string; lower?: boolean; className?: string }) {
  return (
    <span className={cn('absolute inset-x-0 h-1/2 overflow-hidden', lower ? 'bottom-0 origin-top rounded-b-[0.26em] bg-forest-800' : 'top-0 origin-bottom rounded-t-[0.26em] bg-forest-700', className)}>
      <span className={cn('absolute inset-x-0 text-center leading-[1.52em]', lower ? 'bottom-0' : 'top-0')}>{digit}</span>
    </span>
  );
}
