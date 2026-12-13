import type { CitySpot } from './BrazilMap';

/** Circles that would touch on the screen, drawn as one over the largest of them. */
export interface Gathered { at: CitySpot; spots: CitySpot[]; count: number }

/** The sizes a circle may have, by how many companies it stands for: five steps read better than a size for each number. */
export const sizes = [{ from: 1, radius: 6 }, { from: 2, radius: 10 }, { from: 10, radius: 13 }, { from: 50, radius: 16 }, { from: 200, radius: 20 }] as const;
export const radiusOf = (count: number): number => Math.max(...sizes.filter(size => count >= size.from).map(size => size.radius));

/**
 * Brings together the cities whose marks would touch, the largest first, until none does; what the map apps do with
 * their pins. The unit is how much of the map one point of the screen covers, so a closer look brings fewer together.
 */
export function gather(spots: CitySpot[], unit: number, reach: (count: number) => number = radiusOf): Gathered[] {
  // a mark can only touch what is in its own square or in the eight around it
  const square = 2 * Math.max(reach(1), reach(Infinity)) * unit;
  let groups: Gathered[] = spots.map(spot => ({ at: spot, spots: [spot], count: spot.count }));
  for (;;) {
    const kept: Gathered[] = [];
    const squares = new Map<string, Gathered[]>();
    for (const group of [...groups].sort((a, b) => b.count - a.count)) {
      const column = Math.floor(group.at.x / square);
      const line = Math.floor(group.at.y / square);
      const beside = [-1, 0, 1].flatMap(dx => [-1, 0, 1].flatMap(dy => squares.get(`${column + dx}:${line + dy}`) ?? []));
      const near = beside.find(other => Math.hypot(other.at.x - group.at.x, other.at.y - group.at.y) < (reach(other.count) + reach(group.count)) * unit);
      if (near) { near.spots = [...near.spots, ...group.spots]; near.count += group.count; continue; }
      const own = { ...group };
      kept.push(own);
      squares.set(`${column}:${line}`, [...(squares.get(`${column}:${line}`) ?? []), own]);
    }
    if (kept.length === groups.length) return kept;
    groups = kept;
  }
}

/** The name a mark carries: its city, and how many others are in it. */
export const nameOf = ({ at, spots }: Gathered) => (spots.length > 1 ? `${at.name} +${spots.length - 1}` : at.name);

/** The marks that can carry the name of their city without a name running over another mark or another name. */
export function named(groups: Gathered[], unit: number): Set<number> {
  const boxes = groups.map(({ at, count }) => { const radius = radiusOf(count) * unit; return [at.x - radius, at.y - radius, at.x + radius, at.y + radius]; });
  const found = new Set<number>();
  for (const group of groups) {
    const { at, count } = group;
    const half = (nameOf(group).length * 3 + 4) * unit;
    const top = at.y + (radiusOf(count) + 2) * unit;
    const box = [at.x - half, top, at.x + half, top + 13 * unit];
    if (boxes.some(other => box[0] < other[2] && box[2] > other[0] && box[1] < other[3] && box[3] > other[1])) continue;
    boxes.push(box);
    found.add(at.code);
  }
  return found;
}
