import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { cn } from '@/lib/utils';
import { frame, states, type MapState } from './brazil';
import { viewOf, wholeView, type View } from './cities';

/** The companies of one city, as the map draws them: one circle, as large as how many they are. */
export interface CitySpot { code: number; name: string; uf: string; x: number; y: number; count: number }

const moving = 520;
const easeOut = (t: number) => 1 - (1 - t) ** 3;
const still = () => window.matchMedia('(prefers-reduced-motion: reduce)').matches;

/** The view goes from where it is to where it is asked, slowing down as it arrives; with reduced motion it is there at once. */
function useView(target: View): View {
  const [view, setView] = useState(target);
  const shown = useRef(view);
  useEffect(() => {
    const from = shown.current;
    if (from.every((value, index) => value === target[index])) return;
    let frameId = 0;
    const start = performance.now();
    const lasting = still() ? 0 : moving;
    const step = (now: number) => {
      const t = lasting === 0 ? 1 : Math.min(1, (now - start) / lasting);
      const eased = easeOut(t);
      const next = from.map((value, index) => value + (target[index] - value) * eased) as View;
      shown.current = next;
      setView(next);
      if (t < 1) frameId = requestAnimationFrame(step);
    };
    frameId = requestAnimationFrame(step);
    return () => cancelAnimationFrame(frameId);
  }, [target]);
  return view;
}

/** How strong a state's green is: nothing, then four steps. The page decides the step of each state. */
export type Tone = 0 | 1 | 2 | 3 | 4;
const tones: Record<Tone, string> = { 0: 'fill-muted', 1: 'fill-primary/15', 2: 'fill-primary/28', 3: 'fill-primary/42', 4: 'fill-primary/58' };

/** A circle under the mouse is a quarter larger, from its own middle. */
const grows = 'origin-center [transform-box:fill-box] transition-[fill,scale] duration-150 ease-out group-hover:scale-125 group-focus-visible:scale-125';

/**
 * Brazil, state by state, with a circle on every city that has a company. A state opens when it is chosen: the map
 * goes to it and the others fade. Our companies are green, with a white ring, and stay on top; the ones of the market
 * are yellow, so one is never taken for the other. Under both, the market of each city is a pale disc, as large as how
 * many establishments it has. The outlines are the IBGE's, drawn once into brazil.ts, so there is no map service
 * behind this and nothing to pay per view. With the mouse on a circle it grows and a box opens over its city.
 */
export function BrazilMap({ spots, prospects, density, toneOf, describe, focus, onFocus, chosen, onChoose, card, className }: {
  spots: CitySpot[]; prospects: CitySpot[]; density: CitySpot[]; toneOf: (uf: string) => Tone; describe: (state: MapState) => string; focus: string | null; onFocus: (uf: string | null) => void;
  chosen: number | null; onChoose: (code: number | null) => void; card: (spot: CitySpot) => ReactNode; className?: string;
}) {
  const focused = focus ? states.find(state => state.uf === focus) ?? null : null;
  const box = focused?.box;
  const target = useMemo<View>(() => (box ? viewOf(box) : wholeView), [box]);
  const view = useView(target);
  // a circle and its number keep their size on the screen, whatever the view and however wide the map is drawn:
  // they are measured in the screen's own points
  const drawing = useRef<SVGSVGElement>(null);
  const [width, setWidth] = useState<number>(frame.width);
  useEffect(() => {
    const svg = drawing.current;
    if (!svg || typeof ResizeObserver === 'undefined') return;
    const watch = new ResizeObserver(([entry]) => { if (entry.contentRect.width > 0) setWidth(entry.contentRect.width); });
    watch.observe(svg);
    return () => watch.disconnect();
  }, []);
  const unit = view[2] / width;
  const visible = focus ? spots.filter(spot => spot.uf === focus) : spots;
  const around = focus ? prospects.filter(spot => spot.uf === focus) : prospects;
  const cloud = focus ? density.filter(spot => spot.uf === focus) : density;
  const most = cloud.reduce((top, spot) => Math.max(top, spot.count), 1);
  const [over, setOver] = useState<number | null>(null);
  const pointed = over === null ? undefined : [visible, around, cloud].flatMap(list => list.filter(spot => spot.code === over))[0];
  const watched = (spot: CitySpot) => ({
    onPointerEnter: () => setOver(spot.code), onPointerLeave: () => setOver(null), onFocus: () => setOver(spot.code), onBlur: () => setOver(null),
  });
  const left = pointed ? ((pointed.x - view[0]) / view[2]) * 100 : 0;
  const top = pointed ? ((pointed.y - view[1]) / view[3]) * 100 : 0;
  const pick = (spot: CitySpot) => { onChoose(spot.code === chosen ? null : spot.code); if (!focus) onFocus(spot.uf); };
  const open = (state: MapState) => { onChoose(null); onFocus(state.uf === focus ? null : state.uf); };

  return <div className={cn('relative w-full', className)}><svg aria-label={focused ? `Mapa de ${focused.name}` : 'Mapa do Brasil'} className="block h-auto w-full select-none" ref={drawing} role="group" viewBox={view.join(' ')}>
    <g>
      {states.map(state => {
        const label = describe(state);
        return <path
          aria-label={label}
          aria-pressed={state.uf === focus}
          className={cn('cursor-pointer stroke-card outline-none transition-[fill,opacity] duration-200 hover:fill-primary/70 focus-visible:fill-primary/70',
            tones[toneOf(state.uf)], focus && state.uf !== focus && 'opacity-40')}
          d={state.d} key={state.uf} onClick={() => open(state)}
          onKeyDown={event => { if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); open(state); } }}
          role="button" strokeLinejoin="round" strokeWidth={1} tabIndex={0} vectorEffect="non-scaling-stroke"
        ><title>{label}</title></path>;
      })}
    </g>
    <g>
      {[...cloud].sort((a, b) => b.count - a.count).map(spot => {
        // the area follows the count, so a city with four times as many is twice as wide
        const radius = Math.max(2.5, 30 * Math.sqrt(spot.count / most)) * unit;
        const label = `${spot.name}, ${spot.uf}: cerca de ${spot.count.toLocaleString('pt-BR')} empresas precisam fazer SIPAT`;
        return <circle {...watched(spot)} aria-label={label} className={cn('cursor-pointer fill-primary/25 stroke-primary/60 outline-none transition-[fill] duration-150 hover:fill-primary/45 focus-visible:fill-primary/45', spot.code === chosen && 'fill-primary/45 stroke-primary')}
          cx={spot.x} cy={spot.y} key={spot.code} onClick={() => pick(spot)} onKeyDown={event => { if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); pick(spot); } }}
          r={radius} role="button" strokeWidth={1} tabIndex={-1} vectorEffect="non-scaling-stroke" />;
      })}
    </g>
    <g>
      {[...around].sort((a, b) => b.count - a.count).map(spot => {
        // it grows slowly and stops: a capital has hundreds, and its ring must not cover the state
        const radius = Math.min(15, 2.2 + 1.9 * Math.log2(1 + spot.count)) * unit;
        const label = `${spot.name}, ${spot.uf}: ${spot.count === 1 ? '1 empresa para prospectar' : `${spot.count} empresas para prospectar`}`;
        return <g {...watched(spot)} aria-label={label} aria-pressed={spot.code === chosen} className="group cursor-pointer outline-none" key={spot.code} onClick={() => pick(spot)}
          onKeyDown={event => { if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); pick(spot); } }} role="button" tabIndex={0}>
          {spot.code === chosen && <circle className="fill-warning/20" cx={spot.x} cy={spot.y} r={radius * 1.8} />}
          <circle className={`fill-signal stroke-warning ${grows} group-hover:fill-warning group-focus-visible:fill-warning`} cx={spot.x} cy={spot.y} r={radius} strokeWidth={1} vectorEffect="non-scaling-stroke" />
          {spot.count > 4 && <text className="pointer-events-none fill-foreground font-semibold group-hover:fill-card group-focus-visible:fill-card" dominantBaseline="central" fontSize={radius * (spot.count > 99 ? 0.8 : 0.95)} textAnchor="middle" x={spot.x} y={spot.y}>{spot.count}</text>}
        </g>;
      })}
    </g>
    <g>
      {[...visible].sort((a, b) => b.count - a.count).map(spot => {
        const radius = (6 + 3 * Math.sqrt(spot.count)) * unit;
        const on = spot.code === chosen;
        return <g {...watched(spot)} aria-label={`${spot.name}, ${spot.uf}: ${spot.count === 1 ? '1 empresa' : `${spot.count} empresas`}`} aria-pressed={on} className="group cursor-pointer outline-none" key={spot.code}
          onClick={() => pick(spot)} onKeyDown={event => { if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); pick(spot); } }}
          role="button" tabIndex={0}>
          {on && <circle className="fill-primary/20" cx={spot.x} cy={spot.y} r={radius * 1.7} />}
          <circle className="fill-none stroke-primary" cx={spot.x} cy={spot.y} r={radius + 2.5 * unit} strokeWidth={1.5} vectorEffect="non-scaling-stroke" />
          <circle className={`fill-primary stroke-card ${grows} group-hover:fill-foreground group-focus-visible:fill-foreground`} cx={spot.x} cy={spot.y} r={radius} strokeWidth={3} vectorEffect="non-scaling-stroke" />
          {spot.count > 1 && <text className="pointer-events-none fill-primary-foreground font-semibold" dominantBaseline="central" fontSize={radius * 1.05} textAnchor="middle" x={spot.x} y={spot.y}>{spot.count}</text>}
        </g>;
      })}
    </g>
  </svg>
    {/* it leans away from the edge it is near, so it never leaves the map; it takes no click from the circles under it */}
    {pointed && <div className="pointer-events-none absolute z-10 w-max max-w-64 rounded-lg border border-border bg-card shadow-lg transition-opacity duration-150 ease-out starting:opacity-0" key={pointed.code}
      style={{ left: `${left}%`, top: `${top}%`, transform: `translate(${-Math.min(100, Math.max(0, left))}%, ${top > 45 ? 'calc(-100% - 20px)' : '20px'})` }}>{card(pointed)}</div>}
  </div>;
}
