/** What the edge of a cover says about the page around it: its colour, and how much plain room it has above and below. */
export type CoverEdge = {
  /** The colour most of the edge has, as `rgb(r g b)`: the page takes it, so the piece has no seam. */
  color: string;
  /** How much of the height is only that colour, from the top and from the bottom (0 to 1). */
  top: number;
  bottom: number;
};

const size = 48;
// how far a channel may be from the edge colour and still count as it (JPEG noise, soft gradients)
const near = 28;

/**
 * Reads the edge of a loaded picture. The colour is the one most of the border has, not the mean: a shape that touches
 * the border (a circle cut by it) must not tint the page. Null when the picture cannot be read (another origin, no canvas).
 */
export function readCoverEdge(image: HTMLImageElement): CoverEdge | null {
  try {
    const canvas = document.createElement('canvas');
    canvas.width = size; canvas.height = size;
    const context = canvas.getContext('2d');
    if (!context) return null;
    context.drawImage(image, 0, 0, size, size);
    const { data } = context.getImageData(0, 0, size, size);
    const at = (x: number, y: number) => (y * size + x) * 4;

    const border: number[] = [];
    for (let y = 0; y < size; y++) {
      for (let x = 0; x < size; x++) {
        const onBorder = x === 0 || y === 0 || x === size - 1 || y === size - 1;
        if (onBorder && data[at(x, y) + 3] >= 200) border.push(at(x, y));
      }
    }
    if (border.length === 0) return null;

    // the fullest bucket of similar colours says which colour it is; the mean of what is near it says it exactly
    const buckets = new Map<number, number>();
    let fullest = 0, fullestCount = 0;
    for (const index of border) {
      const key = (data[index] >> 4) << 8 | (data[index + 1] >> 4) << 4 | data[index + 2] >> 4;
      const count = (buckets.get(key) ?? 0) + 1;
      buckets.set(key, count);
      if (count > fullestCount) { fullest = index; fullestCount = count; }
    }
    const isNear = (index: number, red: number, green: number, blue: number) =>
      data[index + 3] < 200 ||
      (Math.abs(data[index] - red) <= near && Math.abs(data[index + 1] - green) <= near && Math.abs(data[index + 2] - blue) <= near);
    let red = 0, green = 0, blue = 0, count = 0;
    for (const index of border) {
      if (data[index + 3] < 200 || !isNear(index, data[fullest], data[fullest + 1], data[fullest + 2])) continue;
      red += data[index]; green += data[index + 1]; blue += data[index + 2]; count++;
    }
    red = Math.round(red / count); green = Math.round(green / count); blue = Math.round(blue / count);

    const plainRow = (y: number) => {
      for (let x = 0; x < size; x++) if (!isNear(at(x, y), red, green, blue)) return false;
      return true;
    };
    let top = 0, bottom = 0;
    while (top < size && plainRow(top)) top++;
    while (bottom < size - top && plainRow(size - 1 - bottom)) bottom++;
    // a picture of one colour only has nothing to keep: leave it whole
    if (top + bottom >= size) { top = 0; bottom = 0; }
    return { color: `rgb(${red} ${green} ${blue})`, top: top / size, bottom: bottom / size };
  } catch {
    return null;
  }
}

// plain room left around what the piece says, so nothing touches the edge of the phone's strip
const breath = 0.05;
// the least of the piece's height the strip keeps
const least = 0.4;

/**
 * The strip of the cover a phone shows: the piece at full width, without the plain room above and below. Only room of the
 * edge's own colour leaves; text and drawing never do. Returns where the strip starts and how much it keeps (0 to 1).
 */
export function coverStrip(edge: CoverEdge | null): { top: number; keep: number } {
  if (!edge) return { top: 0, keep: 1 };
  let top = Math.max(0, edge.top - breath);
  let bottom = Math.max(0, edge.bottom - breath);
  const cut = top + bottom;
  if (cut > 1 - least) { top *= (1 - least) / cut; bottom *= (1 - least) / cut; }
  return { top, keep: 1 - top - bottom };
}
