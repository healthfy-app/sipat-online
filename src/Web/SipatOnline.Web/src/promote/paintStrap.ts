import { ringColor, steelStops } from '@/signup/badge/cardColors';
import { colors, faded } from '@/ui/colors';
import { angled, rounded } from './cardCanvas';

const { signal } = colors;
const strap = { width: 46, height: 96 };

/** The strap, its ring and the clasp that hold the card. */
export function paintStrap(context: CanvasRenderingContext2D, centre: number) {
  paintBand(context, centre);
  paintRing(context, centre);
  const clasp = { width: 74, height: 36 };
  const claspBox = { x: centre - clasp.width / 2, y: strap.height - clasp.height, ...clasp };
  context.fillStyle = angled(context, claspBox, 180, steelStops);
  rounded(context, claspBox, 8);
  context.fill();
}

function paintBand(context: CanvasRenderingContext2D, centre: number) {
  context.fillStyle = signal;
  context.fillRect(centre - strap.width / 2, 0, strap.width, strap.height);
  context.fillStyle = angled(context, { x: centre - strap.width / 2, y: 0, ...strap }, 90, [[0, faded(colors.white, 32)], [0.4, faded(colors.white, 0)], [1, faded(colors.copper552, 20)]]);
  context.fillRect(centre - strap.width / 2, 0, strap.width, strap.height);
  context.save();
  context.strokeStyle = faded(colors.copper552, 45);
  context.lineWidth = 1.5;
  context.setLineDash([5, 4]);
  for (const x of [centre - strap.width / 2 + 6, centre + strap.width / 2 - 6]) {
    context.beginPath(); context.moveTo(x, 0); context.lineTo(x, strap.height); context.stroke();
  }
  context.restore();
}

function paintRing(context: CanvasRenderingContext2D, centre: number) {
  const ring = { width: 40, height: 58, top: strap.height - 6, border: 7 };
  context.fillStyle = ringColor;
  context.beginPath();
  context.moveTo(centre - ring.width / 2, ring.top);
  context.lineTo(centre - ring.width / 2, ring.top + ring.height - ring.width / 2);
  context.arc(centre, ring.top + ring.height - ring.width / 2, ring.width / 2, Math.PI, 0, true);
  context.lineTo(centre + ring.width / 2, ring.top);
  context.lineTo(centre + ring.width / 2 - ring.border, ring.top);
  context.lineTo(centre + ring.width / 2 - ring.border, ring.top + ring.height - ring.width / 2);
  context.arc(centre, ring.top + ring.height - ring.width / 2, ring.width / 2 - ring.border, 0, Math.PI, false);
  context.lineTo(centre - ring.width / 2 + ring.border, ring.top);
  context.closePath();
  context.fill();
}
