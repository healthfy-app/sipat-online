import { cn } from '@/lib/utils';
import { useSeason } from './useSeason';

const signal = { bulb: 'fill-signal', halo: '[stop-color:var(--color-signal)]' };
const mint = { bulb: 'fill-mint', halo: '[stop-color:var(--color-mint)]' };
const red = { bulb: 'fill-coral-401', halo: '[stop-color:var(--color-coral-401)]' };
const gold = { bulb: 'fill-gold-193', halo: '[stop-color:var(--color-gold-193)]' };
const green = { bulb: 'fill-fern-270', halo: '[stop-color:var(--color-fern-270)]' };

/**
 * One stretch of the wire in each place, with the height of each lamp and how far its glow goes. Over the dark panel
 * of the sign-in the wire sags between its hooks. In the side menu the lamps hang from the line that is already under
 * the brand, in the colours that show on white, and glow less. `from` is how far from the middle the stretch begins:
 * on a phone no lamp falls behind the hat.
 */
const places = {
  panel: { box: 'inset-x-0 top-0', stretch: 240, from: 30, wire: 'M0 0Q120 24 240 0', heights: [12, 17, 17, 12], glow: 12, lamps: [signal, red, signal, mint] },
  menu: { box: 'inset-x-0 top-full max-[861px]:hidden', stretch: 160, from: 0, wire: '', heights: [7, 7, 7, 7], glow: 7, lamps: [gold, red, gold, green] },
};

/**
 * A few small lamps on the operation's screens, at Christmas. One stretch of the wire is drawn, and it repeats from the
 * middle to both sides whatever the width. The glow of half of the lamps grows and calms down again, slowly; with less
 * motion they are all still.
 */
export function SeasonLights({ place }: { place: keyof typeof places }) {
  if (useSeason() !== 'natal') return null;
  const { box, stretch, from, wire, heights, glow, lamps } = places[place];
  const hung = lamps.map((lamp, index) => ({ ...lamp, x: stretch * (index + 0.5) / lamps.length, y: heights[index], light: `brilho-${index}` }));
  const tile = { height: 48, patternTransform: `translate(${from})`, patternUnits: 'userSpaceOnUse', width: stretch, x: '50%' } as const;
  return (
    <span aria-hidden="true" className={cn('pointer-events-none absolute block h-9 overflow-hidden', box)}>
      <svg className="absolute inset-0 size-full">
        <defs>
          {hung.map(({ light, halo }) => (
            <radialGradient id={light} key={light}>
              <stop className={halo} stopOpacity="0.5" />
              <stop className={halo} offset="0.4" stopOpacity="0.16" />
              <stop className={halo} offset="1" stopOpacity="0" />
            </radialGradient>
          ))}
          <pattern id="fio-de-luzes" {...tile}>
            {wire && <path className="fill-none stroke-moss-251/45" d={wire} />}
            {hung.map(({ x, y, bulb, light }) => (
              <g key={light}>
                <circle cx={x} cy={y} fill={`url(#${light})`} r={glow} />
                <path className="stroke-moss-251" d={`M${x} ${y - 7}v3.5`} strokeWidth="2.4" />
                <ellipse className={bulb} cx={x} cy={y} rx="2.5" ry="3.6" />
              </g>
            ))}
          </pattern>
        </defs>
        <rect fill="url(#fio-de-luzes)" height="100%" width="100%" />
      </svg>
      <svg className="absolute inset-0 size-full opacity-0 motion-safe:animate-glow">
        <pattern id="luzes-mais-fortes" {...tile}>
          {hung.filter((_, index) => index % 2 === 0).map(({ x, y, light }) => <circle cx={x} cy={y} fill={`url(#${light})`} key={light} r={glow * 1.4} />)}
        </pattern>
        <rect fill="url(#luzes-mais-fortes)" height="100%" width="100%" />
      </svg>
    </span>
  );
}
