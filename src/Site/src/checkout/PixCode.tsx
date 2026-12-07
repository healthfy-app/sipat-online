/**
 * A QR Code that looks like one and pays nothing: the three corner squares of a real code around a fixed pattern,
 * with "DEMO" in the middle. A real charge brings its own image from the payment gateway.
 */
const size = 25;

function finder(row: number, column: number): boolean | null {
  for (const [top, left] of [[0, 0], [0, size - 7], [size - 7, 0]]) {
    const y = row - top;
    const x = column - left;
    if (y >= -1 && y <= 7 && x >= -1 && x <= 7) {
      if (y === -1 || y === 7 || x === -1 || x === 7) return false;
      return y === 0 || y === 6 || x === 0 || x === 6 || (y >= 2 && y <= 4 && x >= 2 && x <= 4);
    }
  }
  return null;
}

const path = (() => {
  let seed = 7;
  const next = () => { seed = (seed * 9301 + 49297) % 233280; return seed / 233280; };
  let d = '';
  for (let row = 0; row < size; row++) {
    for (let column = 0; column < size; column++) {
      const fixed = finder(row, column);
      const middle = Math.abs(row - 12) <= 3 && Math.abs(column - 12) <= 4;
      const dark = fixed ?? (!middle && next() > 0.52);
      if (dark) d += `M${column} ${row}h1v1h-1z`;
    }
  }
  return d;
})();

export function PixCode() {
  return (
    <svg viewBox={`-2 -2 ${size + 4} ${size + 4}`} role="img" aria-label="QR Code de demonstração: não paga nada" shapeRendering="crispEdges" className="size-[200px]">
      <rect x="-2" y="-2" width={size + 4} height={size + 4} fill="#ffffff" />
      <path d={path} fill="#0b241f" />
      <rect x="8.4" y="10" width="8.2" height="5" rx="1" fill="#ffd166" />
      <text x="12.5" y="13.45" textAnchor="middle" fontSize="2.6" fontWeight="800" fill="#0b241f" fontFamily="'Plus Jakarta Sans', sans-serif" shapeRendering="geometricPrecision">DEMO</text>
    </svg>
  );
}
