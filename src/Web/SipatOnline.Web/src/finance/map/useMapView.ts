import { useCallback, useEffect, useRef, useState, type PointerEvent, type RefObject } from 'react';
import { frame } from './brazil';
import { closest, wholeView, type View } from './cities';

const moving = 520;
const easeOut = (t: number) => 1 - (1 - t) ** 3;
const still = () => window.matchMedia('(prefers-reduced-motion: reduce)').matches;
/** A hand that moved less than this was pressing, not dragging. */
const steady = 4;
const [edgeX, edgeY, widest, tallest] = wholeView;
const widthWithin = (width: number) => Math.min(widest, Math.max(frame.width / closest, width));

/** A view the map can have: no wider than Brazil, no closer than the limit, and with the country always in it. */
function keepIn([x, y, width]: View): View {
  const w = widthWithin(width);
  const h = (w * frame.height) / frame.width;
  const spare = 0.4 * (1 - w / widest);
  return [Math.min(edgeX + widest - w * (1 - spare), Math.max(edgeX - w * spare, x)), Math.min(edgeY + tallest - h * (1 - spare), Math.max(edgeY - h * spare, y)), w, h];
}

/**
 * The view of the map and the ways to change it. It goes from where it is to where it is asked, slowing down as it
 * arrives; with reduced motion it is there at once. The wheel zooms with Ctrl, and on a phone two fingers do, so one
 * finger or a plain wheel over the map still rolls the page.
 */
export function useMapView(drawing: RefObject<SVGSVGElement | null>) {
  const [view, setView] = useState<View>(wholeView);
  // where it is going: what is drawn on the map is decided by it, once, and not at every step of the way
  const [goal, setGoal] = useState<View>(wholeView);
  const now = useRef<View>(wholeView);
  const aim = useRef<View>(wholeView);
  const running = useRef(0);
  const hands = useRef(new Map<number, { x: number; y: number }>());
  const dragged = useRef(false);

  const go = useCallback((asked: View, lasting = moving) => {
    const to = keepIn(asked);
    const from = now.current;
    const start = performance.now();
    const time = still() ? 0 : lasting;
    aim.current = to;
    setGoal(to);
    cancelAnimationFrame(running.current);
    const step = (at: number) => {
      const t = time === 0 ? 1 : Math.min(1, Math.max(0, at - start) / time);
      const next = from.map((value, index) => value + (to[index] - value) * easeOut(t)) as View;
      now.current = next;
      setView(next);
      if (t < 1) running.current = requestAnimationFrame(step);
    };
    if (time === 0) step(start); else running.current = requestAnimationFrame(step);
  }, []);
  useEffect(() => () => cancelAnimationFrame(running.current), []);

  /** Closer or farther, around a point of the screen, or around the middle. */
  const zoom = useCallback((times: number, point?: { x: number; y: number }, lasting = 260) => {
    const [x, y, width, height] = aim.current;
    const box = drawing.current?.getBoundingClientRect();
    const across = point && box ? (point.x - box.left) / box.width : 0.5;
    const down = point && box ? (point.y - box.top) / box.height : 0.5;
    const next = widthWithin(width / times);
    go([x + (width - next) * across, y + (height - (next * frame.height) / frame.width) * down, next, 0], lasting);
  }, [drawing, go]);

  useEffect(() => {
    const svg = drawing.current;
    if (!svg) return;
    const roll = (event: WheelEvent) => {
      if (!event.ctrlKey && !event.metaKey) return;
      event.preventDefault();
      zoom(Math.exp(-Math.max(-80, Math.min(80, event.deltaY)) / 160), { x: event.clientX, y: event.clientY }, 120);
    };
    svg.addEventListener('wheel', roll, { passive: false });
    return () => svg.removeEventListener('wheel', roll);
  }, [drawing, zoom]);

  const middle = () => {
    const all = [...hands.current.values()];
    return { x: all.reduce((sum, hand) => sum + hand.x, 0) / all.length, y: all.reduce((sum, hand) => sum + hand.y, 0) / all.length };
  };
  const apart = () => { const [a, b] = [...hands.current.values()]; return b ? Math.hypot(a.x - b.x, a.y - b.y) : 0; };
  const release = (event: PointerEvent) => { hands.current.delete(event.pointerId); };
  const handlers = {
    onPointerDown: (event: PointerEvent) => {
      if (hands.current.size === 0) dragged.current = false;
      hands.current.set(event.pointerId, { x: event.clientX, y: event.clientY });
    },
    onPointerMove: (event: PointerEvent<SVGSVGElement>) => {
      const hand = hands.current.get(event.pointerId);
      if (!hand || (event.pointerType === 'touch' && hands.current.size < 2)) return;
      if (!dragged.current) {
        if (hands.current.size < 2 && Math.hypot(event.clientX - hand.x, event.clientY - hand.y) < steady) return;
        dragged.current = true;
        event.currentTarget.setPointerCapture(event.pointerId);
      }
      const before = middle();
      const gap = apart();
      hands.current.set(event.pointerId, { x: event.clientX, y: event.clientY });
      const after = middle();
      if (gap > 0) zoom(apart() / gap, after, 0);
      const [x, y, width, height] = aim.current;
      const unit = width / event.currentTarget.getBoundingClientRect().width;
      go([x - (after.x - before.x) * unit, y - (after.y - before.y) * unit, width, height], 0);
    },
    onPointerUp: release,
    onPointerCancel: release,
    // what ends a drag is not a click on what happens to be under the hand
    onClickCapture: (event: { stopPropagation: () => void }) => { if (dragged.current) { event.stopPropagation(); dragged.current = false; } },
  };
  return { view, goal, go, zoom, handlers };
}
