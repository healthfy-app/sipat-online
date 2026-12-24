// How what the studio drew becomes the two files of a shot.

import type { PictureRegion, PictureTile, Pixels } from './picture';

/** What was drawn, as a picture holds it: the colours alone again (they were summed already times their cover). */
export function alone(drawn: Float32Array, width: number, height: number) {
  const data = new Uint8ClampedArray(drawn.length);
  for (let at = 0; at < drawn.length; at += 4) {
    const cover = drawn[at + 3];
    if (cover < 0.5) continue;
    data[at] = (drawn[at] * 255) / cover; data[at + 1] = (drawn[at + 1] * 255) / cover; data[at + 2] = (drawn[at + 2] * 255) / cover; data[at + 3] = cover;
  }
  return { data, width, height };
}
export type Shot = ReturnType<typeof alone>;

/** The picture in squares: which hold something, and the part each of those belongs to (-1 while none). */
interface Grid { filled: Uint8Array; group: Int16Array; across: number; down: number }

/** Gives a part to every square that holds something and touches its first, on a side or a corner. */
function spread({ filled, group, across, down }: Grid, start: number, of: number) {
  const waiting = [start];
  group[start] = of;
  while (waiting.length) {
    const at = waiting.pop()!, x = at % across, y = Math.floor(at / across);
    for (let dy = -1; dy <= 1; dy += 1) for (let dx = -1; dx <= 1; dx += 1) {
      const nx = x + dx, ny = y + dy, next = ny * across + nx;
      if (nx < 0 || ny < 0 || nx >= across || ny >= down || !filled[next] || group[next] >= 0) continue;
      group[next] = of;
      waiting.push(next);
    }
  }
}

/** The parts of a picture that hold something, each with the box it fits in: what is far apart is not kept in one box. */
function islands({ data, width: wide, height: tall }: Shot) {
  const step = 16, across = Math.ceil(wide / step), down = Math.ceil(tall / step);
  const group = new Int16Array(across * down).fill(-1);
  const filled = new Uint8Array(across * down);
  for (let y = 0; y < tall; y += 1) for (let x = 0; x < wide; x += 1) if (data[(y * wide + x) * 4 + 3]) filled[Math.floor(y / step) * across + Math.floor(x / step)] = 1;
  const found: { left: number; top: number; right: number; bottom: number; of: number }[] = [];
  const grid: Grid = { filled, group, across, down };
  for (let start = 0; start < filled.length; start += 1) {
    if (!filled[start] || group[start] >= 0) continue;
    const of = found.length;
    spread(grid, start, of);
    found.push({ left: wide, top: tall, right: -1, bottom: -1, of });
  }
  const inGroup = (x: number, y: number) => group[Math.floor(y / step) * across + Math.floor(x / step)];
  for (let y = 0; y < tall; y += 1) for (let x = 0; x < wide; x += 1) {
    if (!data[(y * wide + x) * 4 + 3]) continue;
    const island = found[inGroup(x, y)];
    island.left = Math.min(island.left, x); island.right = Math.max(island.right, x); island.top = Math.min(island.top, y); island.bottom = Math.max(island.bottom, y);
  }
  return { found, inGroup };
}

export interface Taken { lit: Shot; shine: Shot; where: Shot; region: Omit<PictureRegion, 'tiles'> }

/** The light's file of a shot: the three versions of every part side by side, the parts packed in rows. */
export function pack(taken: Taken[], wide: number): { light: Pixels & { data: Uint8ClampedArray<ArrayBuffer> }; regions: PictureRegion[] } {
  const blocks = taken.flatMap((part, index) => {
    const { found, inGroup } = islands(part.lit);
    return found.map(island => ({ index, island, inGroup, wide: island.right - island.left + 1, tall: island.bottom - island.top + 1, x: 0, y: 0 }));
  }).sort((first, second) => second.tall - first.tall);
  const room = Math.max(1200, ...blocks.map(block => block.wide * 3));
  let x = 0, y = 0, rowTall = 0, widest = 1;
  for (const block of blocks) {
    if (x + block.wide * 3 > room) { x = 0; y += rowTall; rowTall = 0; }
    block.x = x; block.y = y;
    x += block.wide * 3;
    rowTall = Math.max(rowTall, block.tall);
    widest = Math.max(widest, x);
  }
  const light = { data: new Uint8ClampedArray(widest * Math.max(1, y + rowTall) * 4), width: widest, height: Math.max(1, y + rowTall) };
  const regions: PictureRegion[] = taken.map(part => ({ ...part.region, tiles: [] }));
  for (const block of blocks) {
    const part = taken[block.index];
    regions[block.index].tiles.push([block.island.left, block.island.top, block.wide, block.tall, block.x, block.y] satisfies PictureTile);
    for (let down = 0; down < block.tall; down += 1) for (let across = 0; across < block.wide; across += 1) {
      const px = block.island.left + across, py = block.island.top + down, from = (py * wide + px) * 4;
      const cover = part.lit.data[from + 3];
      // a point of another island that falls inside this box stays with its own
      if (!cover || block.inGroup(px, py) !== block.island.of) continue;
      [part.lit, part.shine, part.where].forEach((version, turn) => {
        const to = ((block.y + down) * light.width + block.x + turn * block.wide + across) * 4;
        for (let channel = 0; channel < 3; channel += 1) light.data[to + channel] = version.data[from + channel];
        light.data[to + 3] = cover;
      });
    }
  }
  return { light, regions: regions.filter(region => region.tiles.length) };
}
