import { cardColors } from '@/signup/cardColors';
import { printPage } from '@/signup/poster';
import { qrMatrix } from '@/signup/qr';

/** Whose card it is, and where it leads. */
export interface PromotedCompany {
  name: string;
  /** The logo the company's portal shows; null when it shows none (the plans without their own identity get none). */
  logo: string | null;
  color: string | null;
  /** The company's own address, where its people sign in. */
  address: string;
}

/**
 * The card is a page of A4, drawn in pixels: the same picture goes on the phone, in the e-mail and on the wall. It has
 * the look of the signup's poster: the badge on its strap, the company's colour and logo, the code in yellow.
 */
export const CARD_WIDTH = 1080;
export const CARD_HEIGHT = 1527;

export const cardTitle = 'Seus treinamentos estão aqui';
export const cardSteps = ['Aponte a câmera do celular', 'Entre com o seu login e senha', 'Assista e conclua os treinamentos'] as const;
const footer = 'Uso exclusivo de quem trabalha na empresa · SIPAT Online';
const ink = '#0e2a22';
const codeInk = '#0b241f';
const signal = '#ffd166';
const failed = 'Não foi possível gerar o cartaz neste navegador.';

/** The address as people type it. */
export const shownAddress = (address: string): string => address.replace(/^https?:\/\//, '').replace(/\/$/, '');

/** A name for the file, from the company's: letters and numbers only. */
export const cardFileName = (company: string): string =>
  `divulgacao-${company.normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/[^\w]+/g, '-').replace(/^-|-$/g, '').toLowerCase() || 'empresa'}.png`;

const font = (weight: number, size: number) => `${weight} ${size}px "Plus Jakarta Sans", Arial, sans-serif`;

/** The type of the poster, waited for a moment: without it (offline) the card is drawn in the type the device has. */
async function typeReady(): Promise<void> {
  const fonts = document.fonts as FontFaceSet | undefined;
  if (!fonts?.load) return;
  const loading = Promise.all([500, 600, 700, 800].map(weight => fonts.load(font(weight, 32), 'Ãç')));
  await Promise.race([loading.catch(() => undefined), new Promise(resolve => window.setTimeout(resolve, 2500))]);
}

/** The company's logo, or nothing when it does not come in time: the card is still whole without it. */
function loadPicture(source: string): Promise<HTMLImageElement | null> {
  return new Promise(resolve => {
    const picture = new Image();
    // asked as a shared image: one that came from elsewhere without that would forbid reading the drawing back
    picture.crossOrigin = 'anonymous';
    const timer = window.setTimeout(() => resolve(null), 6000);
    picture.onload = () => { window.clearTimeout(timer); resolve(picture.naturalWidth > 0 && picture.naturalHeight > 0 ? picture : null); };
    picture.onerror = () => { window.clearTimeout(timer); resolve(null); };
    picture.src = source;
  });
}

/** A rectangle with round corners, drawn with arcs: every browser that draws a canvas draws it. */
function rounded(context: CanvasRenderingContext2D, x: number, y: number, width: number, height: number, radius: number | [number, number, number, number]) {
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
function balanced(context: CanvasRenderingContext2D, text: string, width: number, most: number): string[] {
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
function fitted(context: CanvasRenderingContext2D, text: string, weight: number, size: number, least: number, width: number, most: number) {
  for (let tried = size; ; tried -= 2) {
    context.font = font(weight, tried);
    const lines = balanced(context, text, width, Infinity);
    if (tried <= least || (lines.length <= most && lines.every(line => context.measureText(line).width <= width))) {
      return { size: tried, lines: lines.length <= most ? lines : balanced(context, text, width, most) };
    }
  }
}

/** Lines centred on `x`, the first one starting at `top`. */
function written(context: CanvasRenderingContext2D, lines: readonly string[], x: number, top: number, height: number) {
  context.textAlign = 'center';
  context.textBaseline = 'middle';
  lines.forEach((line, index) => context.fillText(line, x, top + height * index + height / 2));
}

/** A tile drawn at the device's own pixels, repeated at `size` pixels of the card. */
function tile(context: CanvasRenderingContext2D, scale: number, width: number, height: number, view: [number, number], draw: (tile: CanvasRenderingContext2D) => void): CanvasPattern | null {
  const canvas = document.createElement('canvas');
  canvas.width = Math.round(width * scale);
  canvas.height = Math.round(height * scale);
  const inside = canvas.getContext('2d');
  if (!inside) return null;
  inside.scale(canvas.width / view[0], canvas.height / view[1]);
  draw(inside);
  const pattern = context.createPattern(canvas, 'repeat');
  pattern?.setTransform?.(new DOMMatrix().scale(1 / scale));
  return pattern;
}

/** The checker plate of the signup's floor: raised lozenges, each one across the next, the light on their upper edge. */
function plate(context: CanvasRenderingContext2D, scale: number): CanvasPattern | null {
  return tile(context, scale, 72, 72, [40, 40], inside => {
    for (const [x, y, turn] of [[10, 10, -45], [30, 10, 45], [10, 30, 45], [30, 30, -45]]) {
      inside.save();
      inside.translate(x, y);
      inside.rotate((turn * Math.PI) / 180);
      inside.lineWidth = 0.9;
      inside.beginPath(); inside.moveTo(-8, 0); inside.quadraticCurveTo(0, -3.6, 8, 0); inside.quadraticCurveTo(0, 3.6, -8, 0); inside.closePath();
      inside.fillStyle = 'rgba(255,255,255,0.5)'; inside.fill();
      inside.beginPath(); inside.moveTo(-8, 0); inside.quadraticCurveTo(0, -3.6, 8, 0);
      inside.strokeStyle = '#ffffff'; inside.stroke();
      inside.beginPath(); inside.moveTo(-8, 0); inside.quadraticCurveTo(0, 3.6, 8, 0);
      inside.strokeStyle = 'rgba(0,0,0,0.8)'; inside.stroke();
      inside.restore();
    }
  });
}

/** The fine braided waves of an identity card, as the band of the signup's badge has them. */
function guilloche(context: CanvasRenderingContext2D, scale: number): CanvasPattern | null {
  const [lines, height, rows] = [11, 26, 2];
  return tile(context, scale, 103, 89, [60, height * rows], inside => {
    inside.strokeStyle = '#ffffff';
    inside.lineWidth = 0.55;
    // the rows above and below are drawn too, so the tiles meet without a seam
    for (let row = 0; row < rows + 2; row++) {
      const middle = (row - 1) * height + height / 2;
      const shift = row % 2 === 0 ? 0 : 15;
      for (let index = 0; index < lines; index++) {
        const swing = Math.cos((Math.PI * index) / (lines - 1)) * height * 0.95;
        inside.beginPath();
        inside.moveTo(-60 + shift, middle);
        for (let wave = 0; wave < 5; wave++) {
          const x = -60 + shift + wave * 30;
          inside.quadraticCurveTo(x + 15, middle + (wave % 2 === 0 ? -swing : swing), x + 30, middle);
        }
        inside.stroke();
      }
    }
  });
}

/** A linear gradient over a rectangle at a CSS angle, as `linear-gradient(<angle>deg, …)` lays it. */
function angled(context: CanvasRenderingContext2D, x: number, y: number, width: number, height: number, degrees: number, stops: readonly [number, string][]) {
  const angle = (degrees * Math.PI) / 180;
  const [dx, dy] = [Math.sin(angle), -Math.cos(angle)];
  const half = (Math.abs(width * dx) + Math.abs(height * dy)) / 2;
  const [cx, cy] = [x + width / 2, y + height / 2];
  const gradient = context.createLinearGradient(cx - dx * half, cy - dy * half, cx + dx * half, cy + dy * half);
  stops.forEach(([at, color]) => gradient.addColorStop(at, color));
  return gradient;
}

/** Paints the whole card. Every measure is of the 1080 × 1527 page; `scale` only makes it sharper. */
function paint(context: CanvasRenderingContext2D, company: PromotedCompany, logo: HTMLImageElement | null, scale: number) {
  const [width, height] = [CARD_WIDTH, CARD_HEIGHT];
  const { solid, light, deep, soft } = cardColors(company.color);

  // the floor: SIPAT's green, a light from the corner and the plate, barely there
  context.fillStyle = '#12332c';
  context.fillRect(0, 0, width, height);
  const glow = context.createRadialGradient(width * 0.12, -height * 0.08, 0, width * 0.12, -height * 0.08, width * 1.05);
  glow.addColorStop(0, 'rgba(127,224,166,0.22)');
  glow.addColorStop(0.7, 'rgba(127,224,166,0)');
  context.fillStyle = glow;
  context.fillRect(0, 0, width, height);
  const floor = plate(context, scale);
  if (floor) {
    context.save();
    context.globalAlpha = 0.07;
    context.fillStyle = floor;
    context.fillRect(0, 0, width, height);
    context.restore();
  }

  // what is measured before anything of the card is drawn
  const card = { x: 64, top: 100, width: width - 128 };
  const text = card.width - 96;
  const centre = width / 2;
  const logoHeight = logo ? Math.min(92, logo.naturalHeight * (420 / logo.naturalWidth)) : 0;
  const logoBox = logo ? { height: logoHeight, width: logo.naturalWidth * (logoHeight / logo.naturalHeight) } : null;
  const name = fitted(context, company.name, 700, 40, 28, text, 2);
  const nameLine = name.size * 1.2;
  const band = 30 + 22 + 20 + (logoBox ? logoBox.height + 28 + 18 : 0) + name.lines.length * nameLine + 38;
  const title = fitted(context, cardTitle, 800, 76, 56, text, 2);
  const titleLine = title.size * 1.06;
  context.font = font(600, 28);
  const columns = 3;
  const gap = 24;
  const column = (card.width - 80 - gap * (columns - 1)) / columns;
  const steps = cardSteps.map(step => balanced(context, step, column, 3));
  const stepLine = 28 * 1.28;
  const stepsHeight = 58 + 14 + Math.max(...steps.map(lines => lines.length)) * stepLine;
  const typed = shownAddress(company.address);
  const typedFit = fitted(context, typed, 800, 36, 22, text, 1);
  const typedHeight = 26 + 36 + 6 + typedFit.size * 1.3 + 30;
  const bottom = height - 104;
  const codeTop = card.top + band + 44 + title.lines.length * titleLine + 32;
  // the code takes what is left: never so small a phone misses it from a step away, never so big the rest is squeezed
  const room = bottom - codeTop - 36 - stepsHeight - 34 - typedHeight;
  const code = Math.max(300, Math.min(520, room));
  const spare = Math.max(0, room - code) / 2;
  const cardBottom = codeTop + spare + code + spare + 36 + stepsHeight + 34 + typedHeight;

  // the card, white, with the band of the company's colour on top and the line to type at the bottom
  context.save();
  rounded(context, card.x, card.top, card.width, cardBottom - card.top, 60);
  context.shadowColor = 'rgba(0,0,0,0.28)';
  context.shadowBlur = 40;
  context.shadowOffsetY = 16;
  context.fillStyle = '#ffffff';
  context.fill();
  context.restore();
  context.save();
  rounded(context, card.x, card.top, card.width, cardBottom - card.top, 60);
  context.clip();
  context.fillStyle = angled(context, card.x, card.top, card.width, band, 160, [[0, light], [0.48, solid], [1, deep]]);
  context.fillRect(card.x, card.top, card.width, band);
  const lines = guilloche(context, scale);
  if (lines) {
    context.globalAlpha = 0.16;
    context.fillStyle = lines;
    context.fillRect(card.x, card.top, card.width, band);
    context.globalAlpha = 1;
  }
  context.fillStyle = soft;
  context.fillRect(card.x, cardBottom - typedHeight, card.width, typedHeight);
  context.restore();

  // the slot of the badge, where the ring goes through
  let y = card.top + 30;
  context.fillStyle = 'rgba(11,21,18,0.85)';
  rounded(context, centre - 78, y, 156, 22, 11);
  context.fill();
  y += 22 + 20;
  if (logo && logoBox) {
    const plateWidth = Math.max(logoBox.width + 48, logoBox.height + 28);
    context.fillStyle = '#ffffff';
    rounded(context, centre - plateWidth / 2, y, plateWidth, logoBox.height + 28, 26);
    context.fill();
    context.drawImage(logo, centre - logoBox.width / 2, y + 14, logoBox.width, logoBox.height);
    y += logoBox.height + 28 + 18;
  }
  context.fillStyle = '#ffffff';
  context.font = font(700, name.size);
  written(context, name.lines, centre, y, nameLine);

  // the strap, its clasp and the ring that holds the card
  const strap = { width: 46, height: 96 };
  context.fillStyle = signal;
  context.fillRect(centre - strap.width / 2, 0, strap.width, strap.height);
  context.fillStyle = angled(context, centre - strap.width / 2, 0, strap.width, strap.height, 90, [[0, 'rgba(255,255,255,0.32)'], [0.4, 'rgba(255,255,255,0)'], [1, 'rgba(120,72,0,0.2)']]);
  context.fillRect(centre - strap.width / 2, 0, strap.width, strap.height);
  context.save();
  context.strokeStyle = 'rgba(120,72,0,0.45)';
  context.lineWidth = 1.5;
  context.setLineDash([5, 4]);
  for (const x of [centre - strap.width / 2 + 6, centre + strap.width / 2 - 6]) {
    context.beginPath(); context.moveTo(x, 0); context.lineTo(x, strap.height); context.stroke();
  }
  context.restore();
  const ring = { width: 40, height: 58, top: strap.height - 6, border: 7 };
  context.fillStyle = '#aab5ba';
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
  const clasp = { width: 74, height: 36 };
  context.fillStyle = angled(context, centre - clasp.width / 2, strap.height - clasp.height, clasp.width, clasp.height, 180,
    [[0, '#fafcfc'], [0.32, '#c3ccd0'], [0.54, '#8b979d'], [0.74, '#b4bfc4'], [1, '#eef2f3']]);
  rounded(context, centre - clasp.width / 2, strap.height - clasp.height, clasp.width, clasp.height, 8);
  context.fill();

  // what it is
  y = card.top + band + 44;
  context.fillStyle = ink;
  context.font = font(800, title.size);
  if ('letterSpacing' in context) context.letterSpacing = `${-title.size * 0.02}px`;
  written(context, title.lines, centre, y, titleLine);
  if ('letterSpacing' in context) context.letterSpacing = '0px';

  // the code, in the yellow of the signal, on white, with the quiet margin a phone needs around it
  y = codeTop + spare;
  context.fillStyle = signal;
  rounded(context, centre - code / 2, y, code, code, 36);
  context.fill();
  context.fillStyle = '#ffffff';
  rounded(context, centre - code / 2 + 10, y + 10, code - 20, code - 20, 28);
  context.fill();
  const matrix = qrMatrix(company.address);
  const count = matrix.length + 8;
  // each square a whole number of the device's pixels: the edges stay sharp
  const square = Math.floor(((code - 36) * scale) / count) / scale;
  const origin = { x: Math.round((centre - (square * count) / 2) * scale) / scale, y: Math.round((y + code / 2 - (square * count) / 2) * scale) / scale };
  context.fillStyle = codeInk;
  matrix.forEach((line, row) => line.forEach((dark, place) => {
    if (dark) context.fillRect(origin.x + (place + 4) * square, origin.y + (row + 4) * square, square, square);
  }));

  // the three steps, numbered in yellow
  y += code + spare + 36;
  steps.forEach((lines, index) => {
    const x = card.x + 40 + index * (column + gap) + column / 2;
    context.fillStyle = signal;
    context.beginPath();
    context.arc(x, y + 29, 29, 0, Math.PI * 2);
    context.fill();
    context.fillStyle = codeInk;
    context.font = font(800, 32);
    written(context, [String(index + 1)], x, y + 1, 58);
    context.fillStyle = ink;
    context.font = font(600, 28);
    written(context, lines, x, y + 58 + 14, stepLine);
  });

  // for who has no camera: the address to type
  y = cardBottom - typedHeight + 26;
  context.fillStyle = '#30453d';
  context.font = font(500, 27);
  written(context, ['Sem câmera? Digite no navegador:'], centre, y, 36);
  context.fillStyle = ink;
  context.font = font(800, typedFit.size);
  written(context, typedFit.lines, centre, y + 36 + 6, typedFit.size * 1.3);

  context.fillStyle = '#cfe3d8';
  context.font = font(600, 22);
  written(context, [footer], centre, height - 70, 30);
}

/**
 * The card as a PNG picture, 1620 × 2290 by default: sharper than any phone shows it, about 200 dpi on the A4 page, and
 * light enough to send. A logo that cannot be read back is left out, and the rest still comes.
 */
export async function drawPromoteCard(company: PromotedCompany, scale = 1.5): Promise<Blob> {
  await typeReady();
  const logo = company.logo ? await loadPicture(company.logo) : null;
  const draw = async (withLogo: HTMLImageElement | null) => {
    const canvas = document.createElement('canvas');
    canvas.width = Math.round(CARD_WIDTH * scale);
    canvas.height = Math.round(CARD_HEIGHT * scale);
    const context = canvas.getContext('2d');
    if (!context) throw new Error(failed);
    context.scale(scale, scale);
    paint(context, company, withLogo, scale);
    const picture = await new Promise<Blob | null>(resolve => canvas.toBlob(resolve, 'image/png'));
    if (!picture) throw new Error(failed);
    return picture;
  };
  try { return await draw(logo); } catch (error) {
    if (!logo) throw error;
    return draw(null);
  }
}

/** Prints the card on one A4 page, edge to edge: the page is the size of the card. */
export function printCard(picture: Blob, company: string): Promise<void> {
  const address = URL.createObjectURL(picture);
  window.setTimeout(() => URL.revokeObjectURL(address), 120_000);
  const name = company.replace(/[&<>"']/g, letter => `&#${letter.charCodeAt(0)};`);
  return printPage(`<!doctype html><html lang="pt-BR"><head><meta charset="utf-8"><title>Treinamentos · ${name}</title><style>
@page { size: A4 portrait; margin: 0; }
* { box-sizing: border-box; margin: 0; print-color-adjust: exact; -webkit-print-color-adjust: exact; }
html, body { width: 210mm; height: 297mm; overflow: hidden; background: #12332c; }
img { display: block; width: 210mm; height: 296.5mm; object-fit: contain; }
</style></head><body><img alt="" src="${address}"></body></html>`);
}
