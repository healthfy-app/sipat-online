import { useSeason } from './useSeason';

const gold = { bulb: 'fill-signal', halo: '[stop-color:var(--color-signal)]' };
const red = { bulb: 'fill-coral-401', halo: '[stop-color:var(--color-coral-401)]' };
const green = { bulb: 'fill-mint-300', halo: '[stop-color:var(--color-mint-300)]' };

/** The lamps of one stretch of the wire: where each one hangs, its colour, and the name of its glow. */
const lamps = [
  { x: 30, y: 12, glow: 'brilho-1', ...gold },
  { x: 90, y: 17, glow: 'brilho-2', ...red },
  { x: 150, y: 17, glow: 'brilho-3', ...gold },
  { x: 210, y: 12, glow: 'brilho-4', ...green },
];
const stretch = { x: '50%', width: 240, height: 48, patternUnits: 'userSpaceOnUse' } as const;

/**
 * A few small lamps on a wire along the top of what holds them, at Christmas. One stretch of the wire is drawn, and it
 * repeats from the middle to both sides whatever the width. The glow of half of the lamps grows and calms down again,
 * slowly; with less motion they are all still.
 */
export function SeasonLights() {
  if (useSeason() !== 'natal') return null;
  return (
    <span aria-hidden="true" className="pointer-events-none absolute inset-x-0 top-0 block h-9 overflow-hidden">
      <svg className="absolute inset-0 size-full">
        <defs>
          {lamps.map(({ glow, halo }) => (
            <radialGradient key={glow} id={glow}>
              <stop className={halo} stopOpacity="0.5" />
              <stop offset="0.4" className={halo} stopOpacity="0.16" />
              <stop offset="1" className={halo} stopOpacity="0" />
            </radialGradient>
          ))}
          <pattern id="fio-de-luzes" {...stretch}>
            <path d="M0 0Q120 24 240 0" className="fill-none stroke-moss-231/45" />
            {lamps.map(({ x, y, bulb, glow }) => (
              <g key={glow}>
                <circle cx={x} cy={y} r="12" fill={`url(#${glow})`} />
                <path d={`M${x} ${y - 7}v3.5`} strokeWidth="2.4" className="stroke-moss-231" />
                <ellipse cx={x} cy={y} rx="2.5" ry="3.6" className={bulb} />
              </g>
            ))}
          </pattern>
        </defs>
        <rect width="100%" height="100%" fill="url(#fio-de-luzes)" />
      </svg>
      <svg className="absolute inset-0 size-full opacity-0 motion-safe:animate-glow">
        <pattern id="luzes-mais-fortes" {...stretch}>
          {lamps.filter((_, index) => index % 2 === 0).map(({ x, y, glow }) => <circle key={glow} cx={x} cy={y} r="17" fill={`url(#${glow})`} />)}
        </pattern>
        <rect width="100%" height="100%" fill="url(#luzes-mais-fortes)" />
      </svg>
    </span>
  );
}
