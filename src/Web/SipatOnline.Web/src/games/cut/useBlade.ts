import { useEffect, useRef, type RefObject } from 'react';
import type { Point } from '../gameKit';
import { strokeOver } from './cutting';

/** How much of the card a stroke has to cross to cut it, in heights of the card. */
const deepEnough = 0.55;
/** How long the light of the blade stays behind it, and how wide it is at the front. */
const trailMilliseconds = 150;
const trailWidth = 6;

/**
 * The blade, wherever it comes from: `moveTo` takes it to a point of the page, `lift` takes it away. What it crosses of the
 * target is told once a stroke, in the measures of the target; the light behind it is drawn on `trail`.
 */
export function useBlade(target: RefObject<HTMLElement | null>, onCut: (from: Point, to: Point) => void) {
  const trail = useRef<SVGPathElement>(null);
  const path = useRef<(Point & { time: number })[]>([]);
  const stroke = useRef<{ from: Point; length: number } | null>(null);
  const frame = useRef(0);
  useEffect(() => () => window.cancelAnimationFrame(frame.current), []);

  function draw() {
    path.current = path.current.filter(({ time }) => performance.now() - time < trailMilliseconds);
    trail.current?.setAttribute('d', bladeShape(path.current, trail.current.ownerSVGElement!.getBoundingClientRect()));
    frame.current = path.current.length ? window.requestAnimationFrame(draw) : 0;
  }

  function moveTo(point: Point) {
    const last = path.current.at(-1);
    path.current.push({ ...point, time: performance.now() });
    if (!frame.current) frame.current = window.requestAnimationFrame(draw);
    const box = target.current?.getBoundingClientRect();
    if (!last || !box) return;
    const inBox = ({ x, y }: Point) => ({ x: x - box.left, y: y - box.top });
    const over = strokeOver(box, inBox(last), inBox(point));
    if (!over) { stroke.current = null; return; }
    const from = stroke.current?.from ?? over[0];
    const length = (stroke.current?.length ?? 0) + Math.hypot(over[1].x - over[0].x, over[1].y - over[0].y);
    stroke.current = { from, length };
    if (length < box.height * deepEnough) return;
    stroke.current = null;
    onCut(from, over[1]);
  }

  function lift() { path.current = []; stroke.current = null; }

  return { trail, moveTo, lift };
}

/** The light of the blade: wide where it is now, thin where it was. */
function bladeShape(points: Point[], { left, top }: DOMRect) {
  if (points.length < 2) return '';
  const sides = points.map(({ x, y }, place) => {
    const [before, after] = [points[Math.max(0, place - 1)], points[Math.min(points.length - 1, place + 1)]];
    const length = Math.hypot(after.x - before.x, after.y - before.y) || 1;
    const half = trailWidth * place / (points.length - 1);
    const out = { x: -(after.y - before.y) / length * half, y: (after.x - before.x) / length * half };
    return [`${(x - left + out.x).toFixed(1)} ${(y - top + out.y).toFixed(1)}`, `${(x - left - out.x).toFixed(1)} ${(y - top - out.y).toFixed(1)}`];
  });
  return `M${sides.map(([one]) => one).join('L')}L${sides.map(([, other]) => other).reverse().join('L')}Z`;
}
