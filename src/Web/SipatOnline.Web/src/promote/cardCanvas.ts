// What the card is drawn with: round corners, lines of text that fit and gradients, on a plain canvas.

export const font = (weight: number, size: number) => `${weight} ${size}px "Plus Jakarta Sans", Arial, sans-serif`;

interface Box { x: number; y: number; width: number; height: number }

/** A rectangle with round corners, drawn with arcs: every browser that draws a canvas draws it. */
export function rounded(context: CanvasRenderingContext2D, { x, y, width, height }: Box, radius: number | [number, number, number, number]) {
  const [topLeft, topRight, bottomRight, bottomLeft] = typeof radius === 'number' ? [radius, radius, radius, radius] : radius;
  context.beginPath();
  context.moveTo(x + topLeft, y);
  context.arcTo(x + width, y, x + width, y + height, topRight);
  context.arcTo(x + width, y + height, x, y + height, bottomRight);
  context.arcTo(x, y + height, x, y, bottomLeft);
  context.arcTo(x, y, x + width, y, topLeft);
  context.closePath();
}

/** The words in lines no wider than `width`; past `most` lines, the last one ends in "…". */
function wrapped(context: CanvasRenderingContext2D, text: string, width: number, most = Infinity): string[] {
  const lines: string[] = [];
  let line = '';
  for (const word of text.trim().split(/\s+/)) {
    const tried = line ? `${line} ${word}` : word;
    if (!line || context.measureText(tried).width <= width) line = tried;
    else { lines.push(line); line = word; }
  }
  if (line) lines.push(line);
  if (lines.length <= most) return lines;
  let last = lines.slice(most - 1).join(' ');
  while (last.length > 1 && context.measureText(`${last}…`).width > width) last = last.slice(0, -1).trimEnd();
  return [...lines.slice(0, most - 1), `${last}…`];
}

/** The same lines, of even length, as text-wrap: balance does: the narrowest width that keeps their number. */
export function balanced(context: CanvasRenderingContext2D, text: string, width: number, most: number): string[] {
  const lines = wrapped(context, text, width, most);
  if (lines.length < 2) return lines;
  let [narrow, wide] = [width / 2, width];
  for (let round = 0; round < 12; round++) {
    const middle = (narrow + wide) / 2;
    if (wrapped(context, text, middle).length <= lines.length) wide = middle; else narrow = middle;
  }
  return wrapped(context, text, wide, most);
}

/** The largest size, from `size` down to `least`, at which the text fits in `most` lines of `width`. */
export function fitted(context: CanvasRenderingContext2D, text: string, { weight, size, least, width, most }: { weight: number; size: number; least: number; width: number; most: number }) {
  for (let tried = size; ; tried -= 2) {
    context.font = font(weight, tried);
    const lines = balanced(context, text, width, Infinity);
    if (tried <= least || (lines.length <= most && lines.every(line => context.measureText(line).width <= width))) {
      return { size: tried, lines: lines.length <= most ? lines : balanced(context, text, width, most) };
    }
  }
}

/** Lines centred on `x`, the first one starting at `top`. */
export function written(context: CanvasRenderingContext2D, lines: readonly string[], x: number, top: number, height: number) {
  context.textAlign = 'center';
  context.textBaseline = 'middle';
  lines.forEach((line, index) => context.fillText(line, x, top + height * index + height / 2));
}

/** A linear gradient over a rectangle at a CSS angle, as `linear-gradient(<angle>deg, …)` lays it. */
export function angled(context: CanvasRenderingContext2D, { x, y, width, height }: Box, degrees: number, stops: readonly (readonly [number, string])[]) {
  const angle = (degrees * Math.PI) / 180;
  const [dx, dy] = [Math.sin(angle), -Math.cos(angle)];
  const half = (Math.abs(width * dx) + Math.abs(height * dy)) / 2;
  const [cx, cy] = [x + width / 2, y + height / 2];
  const gradient = context.createLinearGradient(cx - dx * half, cy - dy * half, cx + dx * half, cy + dy * half);
  stops.forEach(([at, color]) => gradient.addColorStop(at, color));
  return gradient;
}
