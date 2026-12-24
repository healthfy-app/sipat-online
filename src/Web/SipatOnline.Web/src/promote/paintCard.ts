import { cardColors } from '@/signup/badge/cardColors';
import { qrMatrix } from '@/signup/desk/qr';
import { colors, faded } from '@/ui/colors';
import { angled, font, rounded, written } from './cardCanvas';
import { CARD_HEIGHT, CARD_WIDTH, footer, type PromotedCompany } from './cardContent';
import { layoutCard, type CardLayout } from './cardLayout';
import { guilloche, plate } from './cardPatterns';
import { paintStrap } from './paintStrap';

const { ink, forestDeep: codeInk, signal } = colors;

/** Paints the whole card. Every measure is of the 1080 × 1527 page; `scale` only makes it sharper. */
export function paint(context: CanvasRenderingContext2D, company: PromotedCompany, logo: HTMLImageElement | null, scale: number) {
  paintFloor(context, scale);
  const layout = layoutCard(context, company, logo);
  paintSheet(context, layout, cardColors(company.color), scale);
  paintBadge(context, layout);
  paintStrap(context, layout.centre);
  paintTitle(context, layout);
  paintCode(context, layout, company.address, scale);
  paintSteps(context, layout);
  paintAddress(context, layout);
  paintFooter(context, layout.centre);
}

function paintFloor(context: CanvasRenderingContext2D, scale: number) {
  const [width, height] = [CARD_WIDTH, CARD_HEIGHT];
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
}

function paintSheet(context: CanvasRenderingContext2D, { card, band, cardBottom, typedHeight }: CardLayout, { solid, light, deep, soft }: ReturnType<typeof cardColors>, scale: number) {
  // the card, white, with the band of the company's colour on top and the line to type at the bottom
  const sheet = { x: card.x, y: card.top, width: card.width, height: cardBottom - card.top };
  context.save();
  rounded(context, sheet, 60);
  context.shadowColor = 'rgba(0,0,0,0.28)';
  context.shadowBlur = 40;
  context.shadowOffsetY = 16;
  context.fillStyle = colors.white;
  context.fill();
  context.restore();
  context.save();
  rounded(context, sheet, 60);
  context.clip();
  context.fillStyle = angled(context, { x: card.x, y: card.top, width: card.width, height: band }, 160, [[0, light], [0.48, solid], [1, deep]]);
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
}

function paintBadge(context: CanvasRenderingContext2D, { card, centre, logo, logoBox, name, nameLine }: CardLayout) {
  // the slot of the badge, where the ring goes through
  let y = card.top + 30;
  context.fillStyle = faded(colors.moss815, 85);
  rounded(context, { x: centre - 78, y, width: 156, height: 22 }, 11);
  context.fill();
  y += 22 + 20;
  if (logo && logoBox) {
    const plateWidth = Math.max(logoBox.width + 48, logoBox.height + 28);
    context.fillStyle = colors.white;
    rounded(context, { x: centre - plateWidth / 2, y, width: plateWidth, height: logoBox.height + 28 }, 26);
    context.fill();
    context.drawImage(logo, centre - logoBox.width / 2, y + 14, logoBox.width, logoBox.height);
    y += logoBox.height + 28 + 18;
  }
  context.fillStyle = colors.white;
  context.font = font(700, name.size);
  written(context, name.lines, centre, y, nameLine);
}

function paintTitle(context: CanvasRenderingContext2D, { card, band, centre, title, titleLine }: CardLayout) {
  // what it is
  const y = card.top + band + 44;
  context.fillStyle = ink;
  context.font = font(800, title.size);
  if ('letterSpacing' in context) context.letterSpacing = `${-title.size * 0.02}px`;
  written(context, title.lines, centre, y, titleLine);
  if ('letterSpacing' in context) context.letterSpacing = '0px';
}

function paintCode(context: CanvasRenderingContext2D, { centre, code, codeTop, spare }: CardLayout, address: string, scale: number) {
  // the code, in the yellow of the signal, on white, with the quiet margin a phone needs around it
  const y = codeTop + spare;
  context.fillStyle = signal;
  rounded(context, { x: centre - code / 2, y, width: code, height: code }, 36);
  context.fill();
  context.fillStyle = colors.white;
  rounded(context, { x: centre - code / 2 + 10, y: y + 10, width: code - 20, height: code - 20 }, 28);
  context.fill();
  const matrix = qrMatrix(address);
  const count = matrix.length + 8;
  // each square a whole number of the device's pixels: the edges stay sharp
  const square = Math.floor(((code - 36) * scale) / count) / scale;
  const origin = { x: Math.round((centre - (square * count) / 2) * scale) / scale, y: Math.round((y + code / 2 - (square * count) / 2) * scale) / scale };
  context.fillStyle = codeInk;
  matrix.forEach((line, row) => line.forEach((dark, place) => {
    if (dark) context.fillRect(origin.x + (place + 4) * square, origin.y + (row + 4) * square, square, square);
  }));
}

function paintSteps(context: CanvasRenderingContext2D, { card, column, gap, steps, stepLine, code, codeTop, spare }: CardLayout) {
  // the three steps, numbered in yellow
  const y = codeTop + spare + (code + spare + 36);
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
}

function paintAddress(context: CanvasRenderingContext2D, { centre, cardBottom, typedHeight, typedFit }: CardLayout) {
  // for who has no camera: the address to type
  const y = cardBottom - typedHeight + 26;
  context.fillStyle = colors.moss630;
  context.font = font(500, 27);
  written(context, ['Sem câmera? Digite no navegador:'], centre, y, 36);
  context.fillStyle = ink;
  context.font = font(800, typedFit.size);
  written(context, typedFit.lines, centre, y + 36 + 6, typedFit.size * 1.3);
}

function paintFooter(context: CanvasRenderingContext2D, centre: number) {
  const height = CARD_HEIGHT;
  context.fillStyle = colors.moss102;
  context.font = font(600, 22);
  written(context, [footer], centre, height - 70, 30);
}
