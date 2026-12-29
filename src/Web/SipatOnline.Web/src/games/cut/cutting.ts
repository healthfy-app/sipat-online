import type { Point } from '../gameKit';

export interface Size { width: number; height: number }

/** The part of a stroke that goes over the card, in the measures of the card; null when it goes past it. */
export function strokeOver({ width, height }: Size, from: Point, to: Point): [Point, Point] | null {
  const across = to.x - from.x;
  const down = to.y - from.y;
  let start = 0;
  let end = 1;
  for (const [step, room] of [[-across, from.x], [across, width - from.x], [-down, from.y], [down, height - from.y]]) {
    if (step === 0 && room < 0) return null;
    if (step < 0) start = Math.max(start, room / step);
    if (step > 0) end = Math.min(end, room / step);
  }
  const at = (part: number): Point => ({ x: from.x + across * part, y: from.y + down * part });
  return start <= end ? [at(start), at(end)] : null;
}

/** A card cut in two: the shape of each half, and the way from the cut the first one falls (the other falls the opposite way). */
export interface Halves { shapes: [string, string]; away: Point }

/** The cut follows the stroke, drawn a little to the middle of the card, for both halves to be worth seeing. */
export function halvesOf({ width, height }: Size, from: Point, to: Point): Halves {
  const length = Math.hypot(to.x - from.x, to.y - from.y) || 1;
  const away = { x: -(to.y - from.y) / length, y: (to.x - from.x) / length };
  const through = { x: (from.x + to.x + width) / 4, y: (from.y + to.y + height) / 4 };
  const side = (point: Point) => (point.x - through.x) * away.x + (point.y - through.y) * away.y;
  const corners = [{ x: 0, y: 0 }, { x: width, y: 0 }, { x: width, y: height }, { x: 0, y: height }];
  return { away, shapes: [halfOf(corners, side), halfOf(corners, point => -side(point))] };
}

/** What is on the good side of the line, as a shape to clip with. */
function halfOf(corners: Point[], side: (point: Point) => number) {
  const points = corners.flatMap((corner, place) => {
    const next = corners[(place + 1) % corners.length];
    const [here, there] = [side(corner), side(next)];
    const part = here / (here - there);
    const crossing = here * there < 0 ? [{ x: corner.x + (next.x - corner.x) * part, y: corner.y + (next.y - corner.y) * part }] : [];
    return here >= 0 ? [corner, ...crossing] : crossing;
  });
  return `polygon(${points.map(({ x, y }) => `${x.toFixed(1)}px ${y.toFixed(1)}px`).join(', ')})`;
}
