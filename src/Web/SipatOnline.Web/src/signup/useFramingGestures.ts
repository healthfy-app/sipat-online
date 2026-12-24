import { useRef, type KeyboardEvent, type PointerEvent } from 'react';
import { dragged, keepInside, type ChosenPicture, type Framing } from './framing';

/** The picture being framed, kept by the page so that coming back to this step finds it as it was left. */
export interface PictureSource { picture: ChosenPicture; framing: Framing }

/** Moving the picture under the circle: a finger or the mouse drags, two fingers or the bar bring closer, the arrows nudge. */
export function useFramingGestures({ source, onSource, shown, live }: {
  source: PictureSource | null; onSource: (source: PictureSource) => void;
  /** The side of the circle on screen. */
  shown: number;
  /** The camera is on: there is nothing to drag. */
  live: boolean;
}) {
  const pointers = useRef(new Map<number, { x: number; y: number }>());
  const move = (change: (current: PictureSource) => Framing) => { if (source) onSource({ ...source, framing: change(source) }); };
  const press = (event: PointerEvent<HTMLDivElement>) => {
    if (!source || live) return;
    event.currentTarget.setPointerCapture?.(event.pointerId);
    pointers.current.set(event.pointerId, { x: event.clientX, y: event.clientY });
  };
  const drag = (event: PointerEvent<HTMLDivElement>) => {
    const before = pointers.current.get(event.pointerId);
    if (!source || !before) return;
    const now = { x: event.clientX, y: event.clientY };
    const other = [...pointers.current].find(([id]) => id !== event.pointerId)?.[1];
    pointers.current.set(event.pointerId, now);
    if (!other) { move(current => dragged(current.picture, current.framing, now.x - before.x, now.y - before.y, shown)); return; }
    // two fingers: apart brings closer, together takes away
    const distance = (point: { x: number; y: number }) => Math.max(1, Math.hypot(point.x - other.x, point.y - other.y));
    move(current => keepInside(current.picture, { ...current.framing, zoom: current.framing.zoom * (distance(now) / distance(before)) }));
  };
  const release = (event: PointerEvent<HTMLDivElement>) => { pointers.current.delete(event.pointerId); };
  const nudge = (event: KeyboardEvent<HTMLDivElement>) => {
    const step = { ArrowLeft: [12, 0], ArrowRight: [-12, 0], ArrowUp: [0, 12], ArrowDown: [0, -12] }[event.key];
    if (!source || !step) return;
    event.preventDefault();
    move(current => dragged(current.picture, current.framing, step[0], step[1], shown));
  };
  const zoom = (value: number) => move(current => keepInside(current.picture, { ...current.framing, zoom: value }));
  return { press, drag, release, nudge, zoom };
}
