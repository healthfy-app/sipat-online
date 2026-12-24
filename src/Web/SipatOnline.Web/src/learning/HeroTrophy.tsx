import { cn } from '@/lib/utils';

/** The trophy of the first three of the ranking: gold is the yellow of the ranking badge. */
const podiumColor = { 1: 'text-signal', 2: 'text-steel-103', 3: 'text-copper-280' } as const;

/** The trophy of who finished the training, in the metal of their place in the ranking. */
export function HeroTrophy({ place, underBadge }: { place: number | null | undefined; underBadge: boolean }) {
  const podium = place === 1 || place === 2 || place === 3 ? place : null;
  return <div aria-hidden="true" className={cn('grid min-h-36 place-items-center', underBadge && 'min-[801px]:w-0 min-[801px]:min-w-full', podium ? podiumColor[podium] : 'text-mint')}>
    {/* first, second and third of the ranking: a gold, silver or bronze trophy, with the light of the badge passing over it */}
    <span className="relative block w-[min(100%,10rem)] overflow-hidden rounded-full">
      <svg className="block h-auto w-full" viewBox="0 0 140 140">
        <circle cx="70" cy="70" r="62" fill="currentColor" fillOpacity="0.1" stroke="currentColor" strokeOpacity="0.24" />
        <path d="M48 30h44v24c0 18-9 29-22 29S48 72 48 54V30Z" fill="currentColor" />
        <path d="M48 39H32v11c0 14 8 22 21 23M92 39h16v11c0 14-8 22-21 23" fill="none" stroke="currentColor" strokeLinecap="round" strokeWidth="7" />
        <path d="M70 84v17M51 108h38" fill="none" stroke="currentColor" strokeLinecap="round" strokeWidth="7" />
        <path d="m70 42 3.5 7 7.5 1-5.5 5.2 1.3 7.3-6.8-3.6-6.8 3.6 1.3-7.3-5.5-5.2 7.5-1L70 42Z" fill="var(--color-forest-deep)" />
      </svg>
      {podium && <span className="pointer-events-none absolute inset-y-0 left-0 hidden w-1/4 bg-linear-to-r from-transparent via-white/55 to-transparent motion-safe:block motion-safe:animate-shine" />}
    </span>
  </div>;
}
