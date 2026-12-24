import { useEffect, useMemo, useRef, useState, type KeyboardEvent, type ReactNode } from 'react';
import { cn } from '@/lib/utils';
import { frame, states, type MapState } from './brazil';
import { closest, viewOf, wholeView } from './cities';
import { gather, nameOf, named, radiusOf, type Gathered } from './gather';
import { MapZoom } from './MapZoom';
import { useMapView } from './useMapView';

/** The companies of one city, as the map draws them: one mark, as large as how many they are. */
export interface CitySpot { code: number; name: string; uf: string; x: number; y: number; count: number }

/** How strong a state's green is: nothing, then four steps. The page decides the step of each state. */
export type Tone = 0 | 1 | 2 | 3 | 4;
const tones: Record<Tone, string> = { 0: 'fill-muted', 1: 'fill-primary/15', 2: 'fill-primary/28', 3: 'fill-primary/42', 4: 'fill-primary/58' };

const grows = 'transition-[fill,scale] duration-150 ease-out [transform-box:fill-box] group-hover:scale-110 group-focus-visible:scale-110';
/** Half the width of a pin, and how far the middle of its head is above its point. */
const pin = { radius: 9, rise: 21 };
export const pinShape = 'M0 0C-3 -6 -9 -11 -9 -21A9 9 0 1 1 9 -21C9 -11 3 -6 0 0Z';
const pressed = (act: () => void) => (event: KeyboardEvent) => { if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); act(); } };
const companies = (count: number) => (count === 1 ? '1 empresa' : `${count.toLocaleString('pt-BR')} empresas`);
const others = (group: Gathered) => `${group.spots.length - 1} ${group.spots.length === 2 ? 'cidade' : 'cidades'}`;

/**
 * Brazil, state by state, closer and closer: the country, a state, a region, a city and its neighbours. Our companies
 * are green pins and the ones to go after are yellow circles, so the shape tells them apart as well as the colour.
 * Marks that would touch are one, with the sum, and come apart as the map gets closer; a click on one of those goes to
 * its cities. With a state open, a pale disc under each city says how large its market is. The outlines are the IBGE's,
 * drawn once into brazil.ts, so there is no map service behind this and nothing to pay per view.
 */
export function BrazilMap({ spots, prospects, density, toneOf, describe, focus, onFocus, chosen, onChoose, card, className }: {
  spots: CitySpot[]; prospects: CitySpot[]; density: CitySpot[]; toneOf: (uf: string) => Tone; describe: (state: MapState) => string; focus: string | null; onFocus: (uf: string | null) => void;
  chosen: number | null; onChoose: (code: number | null) => void; card: (spot: CitySpot) => ReactNode; className?: string;
}) {
  const drawing = useRef<SVGSVGElement>(null);
  const { view, goal, go, zoom, handlers } = useMapView(drawing);
  const focused = focus ? states.find(state => state.uf === focus) ?? null : null;
  // a state opens whole, unless the map is already closer than that, over it
  const heading = useRef(goal);
  useEffect(() => { heading.current = goal; }, [goal]);
  useEffect(() => {
    if (!focused) { go(wholeView); return; }
    const whole = viewOf(focused.box);
    const [x, y, across, down] = heading.current;
    const [x0, y0, x1, y1] = focused.box;
    const over = x + across / 2 > x0 && x + across / 2 < x1 && y + down / 2 > y0 && y + down / 2 < y1;
    if (!over || across > whole[2]) go(whole);
  }, [focused, go]);

  // a mark and its number keep their size on the screen, whatever the view and however wide the map is drawn
  const [width, setWidth] = useState<number>(frame.width);
  useEffect(() => {
    const svg = drawing.current;
    if (!svg || typeof ResizeObserver === 'undefined') return;
    const watch = new ResizeObserver(([entry]) => { if (entry.contentRect.width > 0) setWidth(entry.contentRect.width); });
    watch.observe(svg);
    return () => watch.disconnect();
  }, []);
  // on a phone the marks are a little smaller, as the country is
  const scale = width < 420 ? 0.85 : 1;
  const unit = (view[2] / width) * scale;
  // the marks come together by half steps of the zoom, not at every point of it, so they hold still while the map moves
  const reach = frame.width / 2 ** (Math.floor(Math.log2(frame.width / goal[2]) * 2) / 2) / width * scale;
  const circles = useMemo(() => gather(focus ? prospects.filter(spot => spot.uf === focus) : prospects, reach), [prospects, focus, reach]);
  const pins = useMemo(() => gather(focus ? spots.filter(spot => spot.uf === focus) : spots, reach, () => pin.radius), [spots, focus, reach]);
  const names = useMemo(() => (focus ? named(circles, reach) : new Set<number>()), [circles, focus, reach]);
  const cloud = useMemo(() => density.filter(spot => spot.uf === focus), [density, focus]);
  const most = cloud.reduce((top, spot) => Math.max(top, spot.count), 1);
  // the area follows the count, so a city with four times as many is twice as wide; a speck says nothing and is left out
  const discOf = (count: number) => 28 * Math.sqrt(count / most);
  const deeper = goal[2] > (frame.width / closest) * 1.01;

  const [over, setOver] = useState<{ key: string; group: Gathered } | null>(null);
  const watched = (key: string, group: Gathered) => ({
    onPointerEnter: () => setOver({ key, group }), onPointerLeave: () => setOver(null), onFocus: () => setOver({ key, group }), onBlur: () => setOver(null),
  });
  const left = over ? ((over.group.at.x - view[0]) / view[2]) * 100 : 0;
  const top = over ? ((over.group.at.y - view[1]) / view[3]) * 100 : 0;
  const pick = ({ at, spots: cities }: Gathered) => {
    setOver(null);
    if (cities.length > 1 && deeper) {
      const xs = cities.map(city => city.x);
      const ys = cities.map(city => city.y);
      const next = viewOf([Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)], closest);
      // always a step closer, even when its cities already fill the map
      const ratio = Math.min(1, goal[2] / 1.6 / next[2]);
      go([next[0] + (next[2] * (1 - ratio)) / 2, next[1] + (next[3] * (1 - ratio)) / 2, next[2] * ratio, next[3] * ratio]);
      if (!focus && cities.every(city => city.uf === at.uf)) onFocus(at.uf);
      return;
    }
    onChoose(at.code === chosen ? null : at.code);
    if (!focus) onFocus(at.uf);
  };
  const open = (state: MapState) => { onChoose(null); if (state.uf !== focus) onFocus(state.uf); };
  const label = (group: Gathered, whose: string) => `${group.at.name}, ${group.at.uf}${group.spots.length > 1 ? ` e mais ${others(group)}` : ''}: ${companies(group.count)} ${whose}`;
  // closer in, most of the country is out of sight, and what is out of sight is not drawn
  const inSight = ({ x, y }: CitySpot) => x > view[0] - 40 * unit && x < view[0] + view[2] + 40 * unit && y > view[1] - 40 * unit && y < view[1] + view[3] + 40 * unit;
  const holds = (group: Gathered) => chosen !== null && group.spots.some(spot => spot.code === chosen);
  const mark = (key: string, group: Gathered, whose: string) => ({
    ...watched(key, group), 'aria-label': label(group, whose), 'aria-pressed': holds(group), className: 'group cursor-pointer outline-none',
    onClick: () => pick(group), onKeyDown: pressed(() => pick(group)), role: 'button', tabIndex: 0,
  });
  // a pin stands on the circle of its city, so it does not cover the number
  const lift = (at: CitySpot) => circles.reduce((up, circle) => {
    const radius = radiusOf(circle.count);
    return Math.hypot(circle.at.x - at.x, circle.at.y - at.y) < radius * unit ? Math.max(up, radius - 3) : up;
  }, 0);

  return <div className={cn('relative w-full', className)}>
    <svg {...handlers} aria-label={focused ? `Mapa de ${focused.name}` : 'Mapa do Brasil'} className={cn('block h-auto w-full touch-pan-x touch-pan-y rounded-md select-none', view[2] < wholeView[2] * 0.99 && 'cursor-grab active:cursor-grabbing')}
      onDoubleClick={event => zoom(2, { x: event.clientX, y: event.clientY })} ref={drawing} role="group" viewBox={view.join(' ')}>
      <g>
        {states.map(state => {
          const text = describe(state);
          return <path
            aria-label={text} aria-pressed={state.uf === focus}
            className={cn('stroke-card outline-none transition-[fill,opacity] duration-200 focus-visible:fill-primary/70', tones[toneOf(state.uf)],
              state.uf !== focus && 'cursor-pointer hover:fill-primary/70', focus && state.uf !== focus && 'opacity-40')}
            d={state.d} key={state.uf} onClick={() => open(state)} onKeyDown={pressed(() => open(state))}
            role="button" strokeLinejoin="round" strokeWidth={1} tabIndex={0} vectorEffect="non-scaling-stroke"
          ><title>{text}</title></path>;
        })}
      </g>
      <g>
        {cloud.filter(spot => discOf(spot.count) > 2.5 && inSight(spot)).map(spot => {
          const group = { at: spot, spots: [spot], count: spot.count };
          return <circle {...watched(`d${spot.code}`, group)} aria-label={`${spot.name}, ${spot.uf}: cerca de ${spot.count.toLocaleString('pt-BR')} empresas precisam fazer SIPAT`}
            className={cn('cursor-pointer fill-card/30 outline-none transition-[fill] duration-150 hover:fill-card/60', spot.code === chosen && 'fill-card/60')}
            cx={spot.x} cy={spot.y} key={spot.code} onClick={() => pick(group)} r={discOf(spot.count) * unit} role="button" tabIndex={-1} />;
        })}
      </g>
      <g>
        {circles.filter(group => inSight(group.at)).map(group => {
          const { at, count } = group;
          const radius = radiusOf(count) * unit;
          return <g {...mark(`p${at.code}`, group, 'para prospectar')} key={at.code}>
            {/* a finger gets a target of its own size, however small the circle */}
            <circle cx={at.x} cy={at.y} fill="transparent" r={Math.max(radius, 12 * unit)} />
            {holds(group) && <circle className="fill-none stroke-foreground" cx={at.x} cy={at.y} r={radius + 3 * unit} strokeWidth={2} vectorEffect="non-scaling-stroke" />}
            {/* a soft shadow and a thin white ring lift it from the green; a blur per mark would cost more than it shows */}
            <circle className="pointer-events-none fill-foreground/8" cx={at.x} cy={at.y + 1.5 * unit} r={radius + 2.5 * unit} />
            <circle className="pointer-events-none fill-foreground/12" cx={at.x} cy={at.y + unit} r={radius + 1.25 * unit} />
            <circle className={`fill-signal stroke-card ${grows} origin-center`} cx={at.x} cy={at.y} r={radius} strokeWidth={1.5} vectorEffect="non-scaling-stroke" />
            {count > 1 && <text className="pointer-events-none fill-foreground font-semibold tabular-nums" dominantBaseline="central" fontSize={12 * unit} textAnchor="middle" x={at.x} y={at.y}>{count.toLocaleString('pt-BR')}</text>}
            {names.has(at.code) && <text className="pointer-events-none fill-foreground stroke-card font-medium [paint-order:stroke]" dominantBaseline="hanging" fontSize={11 * unit}
              strokeLinejoin="round" strokeWidth={2.5 * unit} textAnchor="middle" x={at.x} y={at.y + radius + 3 * unit}>{nameOf(group)}</text>}
          </g>;
        })}
      </g>
      <g>
        {pins.filter(group => inSight(group.at)).map(group => <g {...mark(`c${group.at.code}`, group, group.count === 1 ? 'cliente' : 'clientes')} key={group.at.code}
          transform={`translate(${group.at.x} ${group.at.y - lift(group.at) * unit}) scale(${unit})`}>
          <path className={`fill-primary stroke-card ${grows} origin-bottom group-hover:fill-foreground group-focus-visible:fill-foreground`} d={pinShape} strokeWidth={2} />
          {group.count > 1
            ? <text className="pointer-events-none fill-primary-foreground font-semibold" dominantBaseline="central" fontSize={11} textAnchor="middle" y={-pin.rise}>{group.count}</text>
            : <circle className="pointer-events-none fill-primary-foreground" cy={-pin.rise} r={3} />}
        </g>)}
      </g>
    </svg>
    <MapZoom closer={deeper} farther={goal[2] < wholeView[2] * 0.99} onWhole={() => { onChoose(null); if (focus) onFocus(null); else go(wholeView); }} onZoom={zoom} />
    {/* it leans away from the edge it is near, so it never leaves the map; it takes no click from the marks under it */}
    {over && <div className="pointer-events-none absolute z-10 w-max max-w-64 rounded-lg border border-border bg-card shadow-lg transition-opacity duration-150 ease-out starting:opacity-0" key={over.key}
      style={{ left: `${left}%`, top: `${top}%`, transform: `translate(${-Math.min(100, Math.max(0, left))}%, ${top > 45 ? 'calc(-100% - 32px)' : '28px'})` }}>
      {over.group.spots.length === 1 ? card(over.group.at) : <div className="grid gap-0.5 p-3 text-left">
        <p className="m-0 text-sm font-semibold">{`${over.group.at.name}, ${over.group.at.uf} e mais ${others(over.group)}`}</p>
        <p className="m-0 text-sm">{companies(over.group.count)} {over.key.startsWith('p') ? 'para prospectar' : 'clientes'}</p>
        <p className="m-0 text-xs text-muted-foreground">Clique para aproximar</p>
      </div>}
    </div>}
  </div>;
}
