import { cardColors, ringColor, steelStops } from '@/signup/cardColors';
import { qrMatrix } from '@/signup/qr';
import { colors, faded } from '@/ui/colors';
import { angled, balanced, fitted, font, rounded, written } from './cardCanvas';
import { CARD_HEIGHT, CARD_WIDTH, cardSteps, cardTitle, footer, shownAddress, type PromotedCompany } from './cardContent';
import { guilloche, plate } from './cardPatterns';

const { ink, forestDeep: codeInk, signal } = colors;

/** Paints the whole card. Every measure is of the 1080 × 1527 page; `scale` only makes it sharper. */
export function paint(context: CanvasRenderingContext2D, company: PromotedCompany, logo: HTMLImageElement | null, scale: number) {
  const [width, height] = [CARD_WIDTH, CARD_HEIGHT];
  const { solid, light, deep, soft } = cardColors(company.color);

  // the floor: SIPAT's green, a light from the corner and the plate, barely there
  context.fillStyle = colors.forest;
  context.fillRect(0, 0, width, height);
  const glow = context.createRadialGradient(width * 0.12, -height * 0.08, 0, width * 0.12, -height * 0.08, width * 1.05);
  glow.addColorStop(0, faded(colors.mint, 22));
  glow.addColorStop(0.7, faded(colors.mint, 0));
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
  context.fillStyle = colors.white;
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
  context.fillStyle = faded(colors.moss815, 85);
  rounded(context, centre - 78, y, 156, 22, 11);
  context.fill();
  y += 22 + 20;
  if (logo && logoBox) {
    const plateWidth = Math.max(logoBox.width + 48, logoBox.height + 28);
    context.fillStyle = colors.white;
    rounded(context, centre - plateWidth / 2, y, plateWidth, logoBox.height + 28, 26);
    context.fill();
    context.drawImage(logo, centre - logoBox.width / 2, y + 14, logoBox.width, logoBox.height);
    y += logoBox.height + 28 + 18;
  }
  context.fillStyle = colors.white;
  context.font = font(700, name.size);
  written(context, name.lines, centre, y, nameLine);

  // the strap, its clasp and the ring that holds the card
  const strap = { width: 46, height: 96 };
  context.fillStyle = signal;
  context.fillRect(centre - strap.width / 2, 0, strap.width, strap.height);
  context.fillStyle = angled(context, centre - strap.width / 2, 0, strap.width, strap.height, 90, [[0, faded(colors.white, 32)], [0.4, faded(colors.white, 0)], [1, faded(colors.copper552, 20)]]);
  context.fillRect(centre - strap.width / 2, 0, strap.width, strap.height);
  context.save();
  context.strokeStyle = faded(colors.copper552, 45);
  context.lineWidth = 1.5;
  context.setLineDash([5, 4]);
  for (const x of [centre - strap.width / 2 + 6, centre + strap.width / 2 - 6]) {
    context.beginPath(); context.moveTo(x, 0); context.lineTo(x, strap.height); context.stroke();
  }
  context.restore();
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
  const clasp = { width: 74, height: 36 };
  context.fillStyle = angled(context, centre - clasp.width / 2, strap.height - clasp.height, clasp.width, clasp.height, 180, steelStops);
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
  context.fillStyle = colors.white;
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
  context.fillStyle = colors.moss630;
  context.font = font(500, 27);
  written(context, ['Sem câmera? Digite no navegador:'], centre, y, 36);
  context.fillStyle = ink;
  context.font = font(800, typedFit.size);
  written(context, typedFit.lines, centre, y + 36 + 6, typedFit.size * 1.3);

  context.fillStyle = colors.moss102;
  context.font = font(600, 22);
  written(context, [footer], centre, height - 70, 30);
}
