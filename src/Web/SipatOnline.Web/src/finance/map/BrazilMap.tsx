import { useEffect, useMemo, useRef, useState } from 'react';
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

/**
 * Brazil, state by state, with a circle on every city that has a company. A state opens when it is chosen: the map
 * goes to it and the others fade. The companies of the market are rings, not full circles, so a client is never taken
 * for one of them. Under both, the market of each city is a pale disc, as large as how many establishments it has. The outlines are the IBGE's, drawn once into brazil.ts, so there is no map service
 * behind this and nothing to pay per view.
 */
export function BrazilMap({ spots, prospects, density, toneOf, describe, focus, onFocus, chosen, onChoose, className }: {
  spots: CitySpot[]; prospects: CitySpot[]; density: CitySpot[]; toneOf: (uf: string) => Tone; describe: (state: MapState) => string; focus: string | null; onFocus: (uf: string | null) => void;
  chosen: number | null; onChoose: (code: number | null) => void; className?: string;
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
  const pick = (spot: CitySpot) => { onChoose(spot.code === chosen ? null : spot.code); if (!focus) onFocus(spot.uf); };
  const open = (state: MapState) => { onChoose(null); onFocus(state.uf === focus ? null : state.uf); };

  return <svg aria-label={focused ? `Mapa de ${focused.name}` : 'Mapa do Brasil'} className={cn('block h-auto w-full select-none', className)} ref={drawing} role="group" viewBox={view.join(' ')}>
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
        const label = `${spot.name}, ${spot.uf}: cerca de ${spot.count.toLocaleString('pt-BR')} obrigadas a ter CIPA`;
        return <circle aria-label={label} className={cn('cursor-pointer fill-primary/25 stroke-primary/60 outline-none transition-[fill] duration-150 hover:fill-primary/45 focus-visible:fill-primary/45', spot.code === chosen && 'fill-primary/45 stroke-primary')}
          cx={spot.x} cy={spot.y} key={spot.code} onClick={() => pick(spot)} onKeyDown={event => { if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); pick(spot); } }}
          r={radius} role="button" strokeWidth={1} tabIndex={-1} vectorEffect="non-scaling-stroke"><title>{label}</title></circle>;
      })}
    </g>
    <g>
      {[...around].sort((a, b) => b.count - a.count).map(spot => {
        const radius = (4.5 + 2.5 * Math.sqrt(spot.count)) * unit;
        const label = `${spot.name}, ${spot.uf}: ${spot.count === 1 ? '1 empresa do mercado' : `${spot.count} empresas do mercado`}`;
        return <g aria-label={label} aria-pressed={spot.code === chosen} className="group cursor-pointer outline-none" key={spot.code} onClick={() => pick(spot)}
          onKeyDown={event => { if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); pick(spot); } }} role="button" tabIndex={0}>
          <title>{label}</title>
          {spot.code === chosen && <circle className="fill-warning/20" cx={spot.x} cy={spot.y} r={radius * 1.8} />}
          <circle className="fill-warning-soft stroke-warning transition-[fill] duration-150 group-hover:fill-warning group-focus-visible:fill-warning" cx={spot.x} cy={spot.y} r={radius} strokeWidth={2} vectorEffect="non-scaling-stroke" />
          {spot.count > 1 && <text className="pointer-events-none fill-warning font-semibold group-hover:fill-warning-soft group-focus-visible:fill-warning-soft" dominantBaseline="central" fontSize={radius * 1.05} textAnchor="middle" x={spot.x} y={spot.y}>{spot.count}</text>}
        </g>;
      })}
    </g>
    <g>
      {[...visible].sort((a, b) => b.count - a.count).map(spot => {
        const radius = (5 + 3 * Math.sqrt(spot.count)) * unit;
        const on = spot.code === chosen;
        return <g aria-label={`${spot.name}, ${spot.uf}: ${spot.count === 1 ? '1 empresa' : `${spot.count} empresas`}`} aria-pressed={on} className="group cursor-pointer outline-none" key={spot.code}
          onClick={() => pick(spot)} onKeyDown={event => { if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); pick(spot); } }}
          role="button" tabIndex={0}>
          <title>{spot.name}, {spot.uf}</title>
          {on && <circle className="fill-primary/20" cx={spot.x} cy={spot.y} r={radius * 1.7} />}
          <circle className="fill-primary stroke-card transition-[fill] duration-150 group-hover:fill-foreground group-focus-visible:fill-foreground" cx={spot.x} cy={spot.y} r={radius} strokeWidth={1.5} vectorEffect="non-scaling-stroke" />
          {spot.count > 1 && <text className="pointer-events-none fill-primary-foreground font-semibold" dominantBaseline="central" fontSize={radius * 1.05} textAnchor="middle" x={spot.x} y={spot.y}>{spot.count}</text>}
        </g>;
      })}
    </g>
  </svg>;
}
