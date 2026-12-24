import { balanced, fitted, font } from './cardCanvas';
import { CARD_HEIGHT, CARD_WIDTH, cardSteps, cardTitle, shownAddress, type PromotedCompany } from './cardContent';

export type CardLayout = ReturnType<typeof layoutCard>;

/** Where everything goes, measured before anything of the card is drawn. */
export function layoutCard(context: CanvasRenderingContext2D, company: PromotedCompany, logo: HTMLImageElement | null) {
  const [width, height] = [CARD_WIDTH, CARD_HEIGHT];
  const card = { x: 64, top: 100, width: width - 128 };
  const text = card.width - 96;
  const centre = width / 2;
  const logoHeight = logo ? Math.min(92, logo.naturalHeight * (420 / logo.naturalWidth)) : 0;
  const logoBox = logo ? { height: logoHeight, width: logo.naturalWidth * (logoHeight / logo.naturalHeight) } : null;
  const name = fitted(context, company.name, { weight: 700, size: 40, least: 28, width: text, most: 2 });
  const nameLine = name.size * 1.2;
  const band = 30 + 22 + 20 + (logoBox ? logoBox.height + 28 + 18 : 0) + name.lines.length * nameLine + 38;
  const title = fitted(context, cardTitle, { weight: 800, size: 76, least: 56, width: text, most: 2 });
  const titleLine = title.size * 1.06;
  context.font = font(600, 28);
  const columns = 3;
  const gap = 24;
  const column = (card.width - 80 - gap * (columns - 1)) / columns;
  const steps = cardSteps.map(step => balanced(context, step, column, 3));
  const stepLine = 28 * 1.28;
  const stepsHeight = 58 + 14 + Math.max(...steps.map(lines => lines.length)) * stepLine;
  const typed = shownAddress(company.address);
  const typedFit = fitted(context, typed, { weight: 800, size: 36, least: 22, width: text, most: 1 });
  const typedHeight = 26 + 36 + 6 + typedFit.size * 1.3 + 30;
  const bottom = height - 104;
  const codeTop = card.top + band + 44 + title.lines.length * titleLine + 32;
  // the code takes what is left: never so small a phone misses it from a step away, never so big the rest is squeezed
  const room = bottom - codeTop - 36 - stepsHeight - 34 - typedHeight;
  const code = Math.max(300, Math.min(520, room));
  const spare = Math.max(0, room - code) / 2;
  const cardBottom = codeTop + spare + code + spare + 36 + stepsHeight + 34 + typedHeight;

  return { card, centre, logo, logoBox, name, nameLine, band, title, titleLine, column, gap, steps, stepLine, typedFit, typedHeight, codeTop, spare, code, cardBottom };
}
